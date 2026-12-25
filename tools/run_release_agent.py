#!/usr/bin/env python3
"""Sequential release agent. Run from the repository root as survival-agent."""
import fcntl
import os
from pathlib import Path
import re
import subprocess
import sys

BRANCH = "integration/unity-mac"
ROADMAP = "RELEASE_ROADMAP.md"
R30_MAX_PASSES = 6
OPENCODE = str(Path.home() / ".opencode/bin/opencode")
ROOT = Path(__file__).resolve().parents[1]
os.chdir(ROOT)

def git(*args):
    return subprocess.check_output(["git", *args], text=True).strip()

def run(*args):
    subprocess.run(args, check=True)

def log(message):
    print(message, flush=True)

def main():
    r30_passes = 0
    lock = open(Path.home() / "release-agent.lock", "w")
    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    while True:
        if git("branch", "--show-current") != BRANCH:
            raise RuntimeError("Unexpected branch")
        if git("status", "--porcelain"):
            raise RuntimeError("Working tree is dirty; review before restarting")
        run("git", "fetch", "origin",
            f"refs/heads/{BRANCH}:refs/remotes/origin/{BRANCH}")
        remote = f"refs/remotes/origin/{BRANCH}"
        head = git("rev-parse", "HEAD")
        upstream = git("rev-parse", remote)
        if head != upstream:
            run("git", "merge", "--ff-only", remote)
            if git("rev-parse", "HEAD") != upstream:
                raise RuntimeError("Local commits differ from remote; review first")
        source = Path(ROADMAP).read_text()
        match = re.search(r"^- \[ \] (R\d{2}) .+$", source, re.M)
        if not match:
            log("No pending tasks. Review tasks marked [~] for external verification.")
            return
        task = match.group(1)
        log("Starting " + task)
        prompt = f"""Прочитай AGENTS.md, STATE.md и {ROADMAP}. Выполни только {task}.
Изучи существующий код и зависимости, реализуй недостающую часть и выполни доступные проверки.
Обнови статус только {task} в {ROADMAP}: [x] при подтверждённом результате,
[~] при необходимости внешней проверки с указанием причины и следующего действия.
Для частичной реализации оставь [ ] и опиши прогресс.
Обнови STATE.md и DEVELOPMENT_LOG.md кратко. Не выдумывай результаты Unity или устройств.
Сохраняй GUID, сцену Island 39 и существующие сохранения.
Не меняй AGENTS.md, CI/CD, настройки Git, этот runner и секреты.
Работай по локальным исходникам и документации. Не вызывай Web Search и другие инструменты, требующие интерактивного ввода. Не выполняй git commit или push. Не удаляй чужие изменения.
"""
        run("timeout", "--kill-after=30s", "90m", OPENCODE, "run",
            "--standalone", "--auto", "--model", "deepseek/deepseek-v4-pro", prompt)
        if git("branch", "--show-current") != BRANCH or git("rev-parse", "HEAD") != upstream:
            raise RuntimeError("Agent changed Git history or branch")
        if git("diff", "--cached", "--name-only"):
            raise RuntimeError("Agent staged changes; review first")
        updated = Path(ROADMAP).read_text()
        if updated == source:
            raise RuntimeError("Task status or evidence was not updated")
        run("git", "diff", "--check")
        run("git", "add", "-A")
        names = git("diff", "--cached", "--name-only", "-z").split("\0")
        for name in filter(None, names):
            if (name == "AGENTS.md" or name.startswith(".github/")
                or name == "tools/run_release_agent.py"
                or Path(name).name.startswith(".env")
                or name.endswith((".pem", ".key", ".p12"))):
                raise RuntimeError("Protected or sensitive file staged: " + name)
        run("git", "diff", "--cached", "--check")
        run("git", "commit", "-m", f"Release {task}: progress")
        run("git", "push", "origin", f"HEAD:refs/heads/{BRANCH}")
        log("Published " + task)
        if task == "R30":
            r30_state = re.search(r"^- \\[( |~|x)\\] R30 .+$", updated, re.M)
            if r30_state and r30_state.group(1) == "~":
                log("Published R30. Pausing for owner visual acceptance before R41.")
                return
            if r30_state and r30_state.group(1) == "x":
                log("R30 was marked complete. Pausing for owner review before R41.")
                return
            if r30_state and r30_state.group(1) == " ":
                r30_passes += 1
                if r30_passes >= R30_MAX_PASSES:
                    log(f"R30 remains pending after {r30_passes} passes; stopping for review.")
                    return
                log(f"R30 remains pending; continuing automatically ({r30_passes}/{R30_MAX_PASSES} passes).")
                continue
            raise RuntimeError("R30 status is missing or malformed after the progress commit")
        if re.search(rf"^- \\[ \\] {task} ", updated, re.M):
            log("Task still pending; review progress before restarting.")
            return

if __name__ == "__main__":
    try:
        main()
    except (OSError, RuntimeError, subprocess.SubprocessError) as error:
        print(f"Stopped: {error}. Working tree preserved for review.", file=sys.stderr, flush=True)
        sys.exit(1)
