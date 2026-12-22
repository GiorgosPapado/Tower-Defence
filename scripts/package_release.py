"""Zips the Windows player and the WebGL build into build/release/ (itch.io uploads).

Run from the repo root: python scripts/package_release.py
Zip entries use forward slashes and the web zip has index.html at its root.
"""
import fnmatch
import hashlib
import os
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "build", "release")
EXCLUDE_DIRS = ("*_BackUpThisFolder_ButDontShipItWithYourGame", "*_DoNotShip")


def entries(folder, prefix=""):
    for base, dirs, files in os.walk(folder):
        dirs[:] = sorted(d for d in dirs if not any(fnmatch.fnmatch(d, p) for p in EXCLUDE_DIRS))
        for name in sorted(files):
            full = os.path.join(base, name)
            yield full, prefix + os.path.relpath(full, folder).replace(os.sep, "/")


def write_zip(name, items):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    if os.path.exists(path):
        os.remove(path)
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for full, arc in items:
            z.write(full, arc)
    digest = hashlib.sha256(open(path, "rb").read()).hexdigest()
    print(f"{path}\n  bytes={os.path.getsize(path)} sha256={digest}")


def main():
    windows = os.path.join(ROOT, "build", "Windows")
    web = os.path.join(ROOT, "build", "WebGL")
    for need in (os.path.join(windows, "Amazefront.exe"), os.path.join(web, "index.html")):
        if not os.path.exists(need):
            sys.exit("missing " + need)
    extra = [(os.path.join(ROOT, f), f) for f in ("LICENSE", "THIRD_PARTY_NOTICES.md")]
    write_zip("Amazefront-windows.zip", list(entries(windows)) + extra)
    write_zip("Amazefront-web.zip", list(entries(web)))


main()
