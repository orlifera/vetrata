#!/usr/bin/env python3
"""Draws the badges for the README and the landing page. GitHub Actions runs this after the tests.

  badges.py coverage TESTS.xcresult         prints the share of Sources/Core that the tests run
  badges.py draw FOLDER TESTS VERSION [N]   writes the three pictures and badges.json
"""
import json, pathlib, subprocess, sys

LABEL = "core coverage"
GREEN, AMBER, RED, BLUE = "#2e7d32", "#8a5a00", "#b3261e", "#1f5f99"


def coverage(bundle):
    report = json.loads(subprocess.check_output(["xcrun", "xccov", "view", "--report", "--json", bundle]))
    files = [f for t in report["targets"] if t["name"].endswith(".xctest") for f in t["files"] if "/Sources/Core/" in f["path"]]
    lines = sum(f["executableLines"] for f in files)
    if not lines:
        sys.exit("No coverage for Sources/Core")
    # Rounded down, so that 100 means all of it.
    return 100 * sum(f["coveredLines"] for f in files) // lines


def width(text):
    return round(sum(3.9 if c in "ijl.,!1 " else 5 if c in "frt" else 10.5 if c in "mw%" else 7.1 for c in text))


def badge(label, value, color):
    a, b = width(label), width(value)
    w = a + b + 34
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="24" viewBox="0 0 {w} 24" role="img" aria-label="{label}: {value}">
<title>{label}: {value}</title>
<clipPath id="r"><rect width="{w}" height="24" rx="6"/></clipPath>
<g clip-path="url(#r)"><path fill="#33302c" d="M0 0h{a + 17}v24H0z"/><path fill="{color}" d="M{a + 17} 0h{b + 17}v24h-{b + 17}z"/></g>
<g fill="#fff" font-family="Verdana,DejaVu Sans,Geneva,sans-serif" font-size="11.5"><text x="9" y="16" textLength="{a}">{label}</text><text x="{a + 25}" y="16" textLength="{b}">{value}</text></g>
</svg>
"""


def draw(folder, tests, version, share=None):
    out = pathlib.Path(folder)
    out.mkdir(parents=True, exist_ok=True)
    pictures = {"tests": ("tests", tests, GREEN if tests == "passing" else RED), "version": ("version", version, BLUE)}
    if share is not None:
        pictures["coverage"] = (LABEL, f"{share}%", GREEN if share >= 80 else AMBER if share >= 50 else RED)
    for name, parts in pictures.items():
        (out / f"{name}.svg").write_text(badge(*parts))
    (out / "badges.json").write_text(json.dumps({"version": version, "tests": tests, "coverage": share}) + "\n")


if __name__ == "__main__":
    match sys.argv[1:]:
        case ["coverage", bundle]:
            print(coverage(bundle))
        case ["draw", folder, tests, version, *rest]:
            draw(folder, tests, version, int(rest[0]) if rest and rest[0] else None)
        case _:
            sys.exit(__doc__)
