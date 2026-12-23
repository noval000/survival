#!/usr/bin/env python3
"""Static C# checks for the Unity project without Unity or a C# compiler.

Conservative linter (not a compiler). Detects problems that would break the
Unity assemblies `Assembly-CSharp` (Assets/_Game/Scripts) and
`Assembly-CSharp-Editor` (Assets/_Game/Editor):

  * unbalanced braces / brackets / parentheses per file (CS1513 and friends);
  * duplicate top-level type declarations across one assembly (CS0101).

The lexer blanks string/char literals, verbatim and interpolated strings, and
comments, so regular-expression text and interpolated expressions do not count
against brace balance. External symbols are not resolved; the goal is to catch
accidental breakage in the game's own code.

Run from any directory with: python3 tools/validate_csharp_static.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
TUTORIAL = ROOT / "IslandSurvival/Assets/TutorialInfo/Scripts"

IDENT = r"[A-Za-z_][A-Za-z0-9_]*"
TYPE_DECL = re.compile(
    r"\b(class|struct|enum|interface|record)\s+(" + IDENT + r")\b"
)
NS_DECL = re.compile(r"\bnamespace\s+(" + IDENT + r"(?:\." + IDENT + r")*)\b")


def code_only(text: str) -> str:
    """Blank strings, chars and comments, preserving newlines and code text."""
    out: list[str] = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        # Line comment.
        if c == "/" and nxt == "/":
            while i < n and text[i] != "\n":
                out.append(" ")
                i += 1
            continue
        # Block comment.
        if c == "/" and nxt == "*":
            out += [" ", " "]
            i += 2
            while i < n and not (text[i] == "*" and i + 1 < n and text[i + 1] == "/"):
                out.append("\n" if text[i] == "\n" else " ")
                i += 1
            if i < n:
                out += [" ", " "]
                i += 2
            continue
        # Interpolated string: $"..." or $@"...".
        if c == "$" and nxt in ('"', "@"):
            verbatim = nxt == "@"
            out += [" ", " ", " "] if verbatim else [" ", " "]
            i += 3 if verbatim else 2
            depth = 0
            while i < n:
                ch = text[i]
                if verbatim:
                    if ch == '"':
                        if i + 1 < n and text[i + 1] == '"':
                            out += [" ", " "]
                            i += 2
                            continue
                        out.append(" ")
                        i += 1
                        break
                    if depth == 0 and ch == "{":
                        if i + 1 < n and text[i + 1] == "{":
                            out += [" ", " "]
                            i += 2
                            continue
                        depth = 1
                        out.append(" ")
                        i += 1
                        continue
                    if ch == "}" and depth > 0:
                        if i + 1 < n and text[i + 1] == "}":
                            out += [" ", " "]
                            i += 2
                            continue
                        depth -= 1
                        out.append(" ")
                        i += 1
                        continue
                    if depth > 0 and ch == '"':
                        # nested normal string inside the interpolation
                        out.append(" ")
                        i += 1
                        while i < n:
                            if text[i] == "\\" and i + 1 < n:
                                out += [" ", " "]
                                i += 2
                                continue
                            if text[i] == '"':
                                out.append(" ")
                                i += 1
                                break
                            out.append(" ")
                            i += 1
                        continue
                    out.append(" ")
                    i += 1
                else:
                    if ch == "\\" and i + 1 < n:
                        out += [" ", " "]
                        i += 2
                        continue
                    if ch == '"':
                        out.append(" ")
                        i += 1
                        break
                    if depth == 0 and ch == "{":
                        if i + 1 < n and text[i + 1] == "{":
                            out += [" ", " "]
                            i += 2
                            continue
                        depth = 1
                        out.append(" ")
                        i += 1
                        continue
                    if ch == "}" and depth > 0:
                        if i + 1 < n and text[i + 1] == "}":
                            out += [" ", " "]
                            i += 2
                            continue
                        depth -= 1
                        out.append(" ")
                        i += 1
                        continue
                    if depth > 0 and ch == '"':
                        out.append(" ")
                        i += 1
                        while i < n:
                            if text[i] == "\\" and i + 1 < n:
                                out += [" ", " "]
                                i += 2
                                continue
                            if text[i] == '"':
                                out.append(" ")
                                i += 1
                                break
                            out.append(" ")
                            i += 1
                        continue
                    out.append(" ")
                    i += 1
            continue
        # Verbatim string @"...".
        if c == "@" and nxt == '"':
            out += [" ", " "]
            i += 2
            while i < n:
                if text[i] == '"' and i + 1 < n and text[i + 1] == '"':
                    out += [" ", " "]
                    i += 2
                    continue
                if text[i] == '"':
                    out.append(" ")
                    i += 1
                    break
                out.append(" ")
                i += 1
            continue
        # Normal string "...".
        if c == '"':
            out.append(" ")
            i += 1
            while i < n:
                if text[i] == "\\" and i + 1 < n:
                    out += [" ", " "]
                    i += 2
                    continue
                if text[i] == '"':
                    out.append(" ")
                    i += 1
                    break
                out.append(" ")
                i += 1
            continue
        # Char literal '...'.
        if c == "'":
            out.append(" ")
            i += 1
            while i < n:
                if text[i] == "\\" and i + 1 < n:
                    out += [" ", " "]
                    i += 2
                    continue
                if text[i] == "'":
                    out.append(" ")
                    i += 1
                    break
                out.append(" ")
                i += 1
            continue
        out.append(c)
        i += 1
    return "".join(out)


def brace_balance(path: Path, code: str) -> list[str]:
    problems = []
    stack: list[tuple[str, int]] = []
    pairs = {"}": "{", ")": "(", "]": "["}
    line = 1
    for ch in code:
        if ch == "\n":
            line += 1
            continue
        if ch in "{([":
            stack.append((ch, line))
        elif ch in "})]":
            if not stack:
                problems.append(f"{path.name}:{line}: unexpected '{ch}'")
                continue
            if stack[-1][0] != pairs[ch]:
                problems.append(
                    f"{path.name}:{line}: mismatched '{ch}' "
                    f"(opened '{stack[-1][0]}' at {stack[-1][1]})"
                )
                stack.pop()
                continue
            stack.pop()
    for ch, ln in stack:
        problems.append(f"{path.name}:{ln}: unclosed '{ch}'")
    return problems


def collect_top_level_types(code: str) -> list[tuple[str, bool]]:
    """Return (name, is_partial) for types declared directly in a namespace."""
    # Track brace nesting of namespace and type bodies to isolate top-level.
    results: list[tuple[str, bool]] = []
    # Walk tokens; depth counts { - } of namespace/type blocks.
    i = 0
    n = len(code)
    # We only need to know whether a type is inside another type's braces.
    # namespace depth is tracked separately because a namespace does not make a
    # type nested; a type block does.
    type_depth = 0  # number of enclosing type braces
    brace_stack: list[str] = []  # 'n' for namespace, 't' for type
    pos = 0
    while pos < n:
        m = TYPE_DECL.search(code, pos)
        if not m:
            break
        name = m.group(2)
        # Determine whether it is partial.
        before = code[max(0, m.start() - 30):m.start()]
        is_partial = bool(re.search(r"\bpartial\b", before))
        # Count enclosing type braces by scanning from start using a lightweight
        # brace counter that ignores namespaces.
        depth = 0
        for ch in code[:m.start()]:
            if ch == "{":
                depth += 1
            elif ch == "}":
                depth -= 1
        # A type at depth == (number of open namespace braces) is top-level.
        # Compute namespace depth (number of open namespaces at this point).
        ns_depth = 0
        for mm in NS_DECL.finditer(code, 0, m.start()):
            ns_depth += 1
        # Determine how many of the open braces are namespace braces.
        # Namespace braces open after their declaration; types inside add depth.
        # Compare: type is top-level iff its brace depth equals namespace depth.
        if depth == ns_depth:
            results.append((name, is_partial))
        pos = m.end()
    return results


def main() -> int:
    script_files = sorted(p for p in SCRIPTS.rglob("*.cs"))
    editor_files = sorted(p for p in EDITOR.rglob("*.cs"))
    tutorial_files = sorted(p for p in TUTORIAL.rglob("*.cs"))
    all_files = script_files + editor_files + tutorial_files

    problems: list[str] = []
    code_by_path: dict[Path, str] = {}
    decls: dict[str, list[tuple[Path, bool]]] = {}

    for path in all_files:
        try:
            text = path.read_text(encoding="utf-8")
        except OSError as exc:
            problems.append(f"{path}: cannot read: {exc}")
            continue
        code = code_only(text)
        code_by_path[path] = code
        problems.extend(brace_balance(path, code))
        for name, is_partial in collect_top_level_types(code):
            decls.setdefault(name, []).append((path, is_partial))

    for name, entries in decls.items():
        non_partial = [p for p, partial in entries if not partial]
        if len(non_partial) > 1:
            problems.append(
                f"duplicate type '{name}' in "
                + ", ".join(str(p) for p, _ in non_partial)
            )

    if problems:
        print(f"{len(problems)} problem(s) found:")
        for p in problems:
            print("  " + p)
        return 1
    total_types = sum(len(v) for v in decls.values())
    print(
        f"OK: {len(all_files)} files, {total_types} type declarations; "
        f"brace balance and duplicate top-level type checks passed."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
