#!/usr/bin/env python3
"""Build and run an authenticated, private Mac server. No router changes."""
import argparse
import hashlib
import ssl
import ipaddress
import json
import os
from pathlib import Path
import plistlib
import re
import secrets
import shlex
import shutil
import socket
import subprocess as sp
import sys
import tempfile
import time

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
PROJECT = REPO / "IslandSurvival"
HOME = Path.home() / "Library/Application Support/IslandSurvivalLAN"
PKI = HOME / "pki"
COMPOSE = ["docker", "compose", "-p", "island39lan", "-f", str(REPO / "persistence/compose.yaml"),
           "-f", str(HERE / "lan.compose.yaml")]
PRIVATE = tuple(map(ipaddress.ip_network, ("10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16")))


def output(*args):
    return sp.check_output(args, text=True).strip()


def lan_address():
    # A VPN may own the default route while Wi-Fi remains reachable by phones.
    candidates = []
    try:
        ports = output("/usr/sbin/networksetup", "-listallhardwareports")
        blocks = re.split(r"\n\s*\n", ports)
        for block in blocks:
            if re.search(r"(?m)^Hardware Port: Wi-Fi$", block):
                device = re.search(r"(?m)^Device: (en\d+)$", block)
                if device:
                    candidates.append(device[1])
    except (OSError, sp.CalledProcessError):
        pass
    if not candidates:
        try:
            route = output("/sbin/route", "-n", "get", "default")
            interface = re.search(r"interface:\s*(en\d+)", route)
            if interface:
                candidates.append(interface[1])
        except (OSError, sp.CalledProcessError):
            pass
    if not candidates:
        try:
            candidates.extend(sorted(set(re.findall(r"(?m)^Device: (en\d+)$", output(
                "/usr/sbin/networksetup", "-listallhardwareports")))))
        except (OSError, sp.CalledProcessError):
            pass
    ip = None
    for interface in dict.fromkeys(candidates):
        try:
            address = ipaddress.ip_address(output("/usr/sbin/ipconfig", "getifaddr", interface))
        except (OSError, sp.CalledProcessError, ValueError):
            continue
        if address.version == 4 and any(address in net for net in PRIVATE):
            ip = address
            break
    if ip is None:
        raise SystemExit("Не найден частный IPv4 Wi-Fi. Подключите Mac к обычной сети Wi-Fi и проверьте VPN.")
    host = output("/usr/sbin/scutil", "--get", "LocalHostName").lower() + ".local"
    if not re.fullmatch(r"[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.local", host):
        raise SystemExit("Проверьте имя Mac в настройках общего доступа.")
    if not any(ip in net for net in PRIVATE) or str(ip) not in socket.gethostbyname_ex(host)[2]:
        raise SystemExit("Имя Bonjour не указывает на частный адрес Mac. Запуск отменён.")
    return host, str(ip)


def private_config(host):
    path = HOME / "keys.json"
    if path.exists():
        sp.run([sys.executable, HERE / "check-private-file.py", path], check=True)
        config = json.loads(path.read_text())
        if config["ISLAND39_GAME_HOST"] != host:
            raise SystemExit("Имя Mac изменилось. Верните прежнее имя для существующих сертификатов.")
        return config
    config = {name: secrets.token_hex(32) for name in
              ("ISLAND39_POSTGRES_PASSWORD", "ISLAND39_DEV_TOKEN", "GAME_SERVER_SHARED_SECRET")}
    config["ISLAND39_GAME_HOST"] = host
    with os.fdopen(os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600), "w") as stream:
        json.dump(config, stream)
    return config


def provision(host, ip, keys):
    ca = PKI / "island39-root-ca.crt.pem"
    cert = PKI / "island39-server.crt.pem"
    key = PKI / "island39-server.key.pem"
    if not PKI.exists():
        sp.run(["bash", HERE / "create-transport-certificates.sh", PKI],
               env=dict(os.environ, ISLAND39_GAME_HOST=host), check=True)
    sp.run(["openssl", "verify", "-purpose", "sslserver", "-verify_hostname", host,
            "-CAfile", ca, cert], check=True)
    target = PROJECT / "Assets/Resources"
    target.mkdir(parents=True, exist_ok=True)
    # Only public information is packaged. Never replace another deployment.
    fingerprint = hashlib.sha256(ssl.PEM_cert_to_DER_cert(cert.read_text())).hexdigest().encode()
    for name, value in (("Island39OnlineCA.txt", ca.read_bytes()),
                        ("Island39OnlineLeaf.txt", fingerprint),
                        ("Island39OnlineHost.txt", (host + "\n").encode())):
        dest = target / name
        if dest.is_symlink() or (dest.exists() and dest.read_bytes() != value):
            raise SystemExit(f"В проекте уже есть другая конфигурация {dest}")
        if not dest.exists():
            with dest.open("xb") as stream:
                stream.write(value)
    return dict(keys, ISLAND39_SERVER_CERTIFICATE_FILE=str(cert),
                ISLAND39_SERVER_PRIVATE_KEY_FILE=str(key), ISLAND39_SERVER_CA_FILE=str(ca),
                SURVIVAL_BIND_IP=ip, ISLAND39_GAME_PORT="7777")


def unity_build_error(log, code):
    """Report the cause without copying authentication data from the Editor log."""
    location = f"Журнал Unity — {log}"
    try:
        with log.open("rb") as stream:
            stream.seek(max(0, os.fstat(stream.fileno()).st_size - 1024 * 1024))
            tail = stream.read().decode("utf-8", errors="replace")
    except OSError:
        tail = ""
    # A transient Licensing::Client warning alone can occur on a successful login.
    if code == 198 or "No valid Unity Editor license found" in tail or "EDITOR_LICENSING_FAILURE" in tail:
        if (sys.platform == "darwin" and sys.stdin and sys.stdin.isatty()
                and "SSH_CONNECTION" not in os.environ):
            try:
                sp.run(["/usr/bin/open", "-a", "Unity Hub"], check=True, capture_output=True)
            except (OSError, sp.CalledProcessError):
                pass  # The instructions below also work if Hub must be opened manually.
        return (f"Unity не смогла подтвердить лицензию редактора (код {code}).\n"
                "Откройте Unity Hub и войдите в аккаунт заново. "
                "В Settings → Licenses нажмите Refresh и проверьте, что лицензия активна.\n"
                "Оставьте Hub открытым, закройте проект в редакторе и повторите из корня проекта\n"
                "python3 tools/mac-island39-server/lan.py start\n" + location)
    # Do not echo arbitrary log lines or command arguments. Show distinct compiler locations.
    errors = re.findall(r"^((?:Assets|Packages)/[\w ./()-]+\.cs\(\d+,\d+\): error CS\d+)",
                        tail, re.MULTILINE)
    if errors:
        return "Unity не смогла скомпилировать C#\n" + "\n".join(list(dict.fromkeys(errors))[:8]) + "\n" + location
    return f"Сборка Unity остановлена (код {code}). {location}"


def build():
    lockfile = PROJECT / "Temp/UnityLockfile"
    if lockfile.exists():
        # VS Code's Unity tooling may create Temp/UnityLockfile while the
        # editor itself is closed. Remove it only when no Unity process points
        # at this exact project, leaving unrelated Unity projects untouched.
        try:
            processes = output("/usr/bin/pgrep", "-alf", "Unity")
        except sp.CalledProcessError:
            processes = ""
        project = str(PROJECT)
        active = []
        for line in processes.splitlines():
            executable = line.split(maxsplit=1)[-1]
            if ("Unity.app/Contents/MacOS/Unity" in executable
                    and ("-projectPath " + project in executable
                         or "-projectPath=\\" + project in executable)):
                active.append(line)
        if active:
            raise SystemExit("Unity Editor ещё использует этот проект:\\n" + "\\n".join(active))
        lockfile.unlink()
    version = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    editor = Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    if not editor.is_file():
        raise SystemExit(f"Не найден Unity {version} в Unity Hub.")
    folder = Path(tempfile.mkdtemp(prefix="build-", dir=HOME))
    bundle = folder / "Island39Server.app"
    log = folder / "build.log"
    print("Сборка сервера. Журнал", log, flush=True)
    result = sp.run([editor, "-batchmode", "-quit", "-projectPath", PROJECT, "-buildTarget", "StandaloneOSX",
                     "-standaloneBuildSubtarget", "Server", "-executeMethod",
                     "IslandSurvival.Editor.DedicatedServerBuildPreflight.BuildOnlineMac", "-logFile", log],
                    env=dict(os.environ, ISLAND39_BUILD_OUTPUT=str(bundle)))
    if result.returncode:
        print(unity_build_error(log, result.returncode), file=sys.stderr)
        raise SystemExit(result.returncode)
    # Unity Dedicated Server may emit either a regular macOS app bundle
    # (Contents/Info.plist + Contents/MacOS/<name>) or a flat server app
    # (Island39Server.app/<name>) depending on the selected subtarget.
    plist = bundle / "Contents/Info.plist"
    if plist.is_file():
        with plist.open("rb") as stream:
            executable_name = plistlib.load(stream).get("CFBundleExecutable")
        candidates = [bundle / "Contents/MacOS" / executable_name] if executable_name else []
    else:
        candidates = [bundle / "IslandSurvival", bundle / "Island39Server"]
    exe = next((candidate for candidate in candidates if candidate.is_file() and os.access(candidate, os.X_OK)), None)
    if exe is None:
        found = [str(candidate.relative_to(folder)) for candidate in folder.rglob("*")
                 if candidate.is_file() and os.access(candidate, os.X_OK)
                 and candidate.name in ("IslandSurvival", "Island39Server")]
        raise SystemExit(f"Не найден исполняемый файл сервера. Найдены кандидаты: {found}. Проверьте {log}")
    (HOME / "last-build.txt").write_text(str(exe))
    return exe


# This only runs inside the LAN project's private API container. There is no
# public world-creation endpoint. Legacy migration retains its populated-world rules.
INIT = """
from app import connect, Jsonb
from world_snapshots import (GAME_WORLD_ID, SERVER_WORLD_OWNER, STATION_CAPABILITY_FLAGS,
                             validate_server_world_payload, load_server_world_bundle)
with connect() as db:
    db.execute("LOCK TABLE game_snapshots IN SHARE ROW EXCLUSIVE MODE")
    rows = db.execute("SELECT COUNT(*) FROM game_snapshots").fetchone()[0]
    if not rows:
        if db.execute("SELECT COUNT(*) FROM accounts").fetchone()[0]:
            raise RuntimeError("Not a new database")
        world = {"buildings": {"version":2, "pieces":[]},
                 "resources":{"scene":GAME_WORLD_ID,"nodes":[]},
                 "drops":{"scene":GAME_WORLD_ID,"drops":[]},
                 "stations":{"stations":[], **dict.fromkeys(STATION_CAPABILITY_FLAGS, True)}}
        for kind, value in world.items():
            validate_server_world_payload(GAME_WORLD_ID, kind, value)
            db.execute("INSERT INTO game_snapshots(world_id,owner_id,kind,payload) VALUES (%s,%s,%s,%s)",
                       (GAME_WORLD_ID,SERVER_WORLD_OWNER,kind,Jsonb(value)))
load_server_world_bundle(connect, GAME_WORLD_ID)
"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("start", "resume", "stop", "status"), default="start", nargs="?")
    action = parser.parse_args().action
    if sys.platform != "darwin" or os.getuid() == 0:
        raise SystemExit("Запускайте от обычного пользователя на Mac.")
    os.umask(0o077)
    for path in ("/usr/local/opt/openssl@3/bin", "/opt/homebrew/opt/openssl@3/bin"):
        if (Path(path) / "openssl").exists():
            os.environ["PATH"] = path + ":" + os.environ["PATH"]
    if not shutil.which("docker"):
        raise SystemExit("Нужен Docker Desktop с Docker Compose.")
    sp.run(["docker", "info", "--format", "{{.ServerVersion}}"], check=True)
    HOME.mkdir(mode=0o700, parents=True, exist_ok=True)
    if HOME.is_symlink() or HOME.stat().st_uid != os.getuid() or HOME.stat().st_mode & 0o077:
        raise SystemExit(f"Требуется личный каталог с правами 700. Проверьте {HOME}")
    if action == "status":
        command = ("from app import connect; from game_server_status import read_status,configured_endpoint_from_environment; "
                   "s=read_status(connect,'Island 39',configured_endpoint_from_environment()); "
                   "print('Сервер доступен' if s['online'] else 'Нет свежего подтверждения от Unity',s); "
                   "raise SystemExit(0 if s['online'] else 1)")
        raise SystemExit(sp.run(["docker", "exec", "island39lan-api-1", "python", "-c", command]).returncode)
    if action == "stop":
        sp.run(["docker", "stop", "island39lan-https-1", "island39lan-api-1", "island39lan-db-1"], check=True)
        return
    if not output("openssl", "version").startswith("OpenSSL "):
        raise SystemExit("Нужен OpenSSL 3. Установите через brew install openssl@3.")
    host, ip = lan_address()
    print(f"Локальная сеть  {host}  {ip}  HTTPS 8010  UDP 7777", flush=True)
    if action == "resume" and not (HOME / "last-build.txt").exists():
        raise SystemExit("Сначала выполните start для сборки сервера.")
    # Do not let two terminal sessions replace each other's containers or game process.
    import fcntl
    guard = os.open(HOME / "launch.lock", os.O_CREAT | os.O_RDWR, 0o600)
    try:
        fcntl.flock(guard, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except BlockingIOError:
        raise SystemExit("Этот сервер уже запущен.")
    os.set_inheritable(guard, True)
    env = provision(host, ip, private_config(host))
    exe = build() if action == "start" else Path((HOME / "last-build.txt").read_text())
    config = dict(ISLAND39_SERVER_EXECUTABLE=str(exe), ISLAND39_BIND_IPV4=ip,
                  ISLAND39_SERVER_LOG_DIR=str(HOME / "logs"), ISLAND39_DATA_DIR=str(HOME / "data"),
                  ISLAND39_GAME_HOST=host, ISLAND39_API_BASE_URL="https://" + host + ":8010",
                  ISLAND39_REQUIRE_GAME_TICKET="1", ISLAND39_DEDICATED_SERVER_READY="1",
                  ISLAND39_GAME_SERVER_SHARED_SECRET=env["GAME_SERVER_SHARED_SECRET"])
    for name in ("ISLAND39_SERVER_CA_FILE", "ISLAND39_SERVER_CERTIFICATE_FILE","ISLAND39_SERVER_PRIVATE_KEY_FILE"):
        config[name] = env[name]
    fd, filename = tempfile.mkstemp(dir=HOME, prefix="launch-")
    with os.fdopen(fd, "w") as stream:
        for name, value in config.items():
            stream.write(name + "=" + shlex.quote(value) + "\n")
    private = HOME / "server.env"
    os.replace(filename, private)
    runner = ["bash", str(HERE / "run.sh")]
    # Local server traffic goes straight to our own nginx listener. Keep the
    # advertised Bonjour name for phones and for TLS identity verification.
    bypass = ",".join(filter(None, (os.environ.get("no_proxy"), os.environ.get("NO_PROXY"),
                                    "127.0.0.1", "localhost", host)))
    launch = dict(os.environ, ISLAND39_SERVER_ENV_FILE=str(private), ISLAND39_LOCAL_HTTPS="1",
                  no_proxy=bypass, NO_PROXY=bypass)
    sp.run(runner + ["--validate"], env=launch, check=True)
    compose_env = dict(os.environ, **env)
    sp.run(COMPOSE + ["up", "-d", "--build"], env=compose_env, check=True)
    for _ in range(45):
        if sp.run(COMPOSE + ["exec", "-T", "api", "python", "-c",
                "import urllib.request; urllib.request.urlopen('http://127.0.0.1:8010/health',timeout=2)"],
                env=compose_env, stderr=sp.DEVNULL).returncode == 0:
            break
        time.sleep(2)
    else:
        raise SystemExit("API не запустился. Проверьте Docker Desktop.")
    sp.run(COMPOSE + ["exec", "-T", "api", "python", "-"], input=INIT, text=True, env=compose_env, check=True)
    print("Проверяю мир через 127.0.0.1:18010 с сертификатом", host, flush=True)
    print("Журнал Unity", HOME / "logs/dedicated-server.log", flush=True)
    os.execvpe("bash", runner, launch)


if __name__ == "__main__":
    try:
        main()
    except (OSError, sp.CalledProcessError) as error:
        raise SystemExit(f"Запуск не завершён. {error}") from None
