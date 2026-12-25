"""PyInstaller entry point for HWBootMaker."""
from pathlib import Path
import os
import sys

if not getattr(sys, "frozen", False):
    root = Path(__file__).resolve().parent
    sys.path.insert(0, str(root / "src"))
    fw = root.parent / "FWAtlas"
    sys.path.insert(0, str(fw / "src"))
    sys.path.insert(0, str(fw / ".builddeps"))
else:
    # FWAtlas core looks for its bundled extractor/SREP via these hooks.
    resources = Path(sys._MEIPASS) / "resources"
    os.environ.setdefault("FWATLAS_7Z", str(resources / "7zip" / "7z.exe"))
    os.environ.setdefault("FWATLAS_RESOURCE_ROOT", str(resources))

from hwbootmaker.cli import main

if __name__ == "__main__":
    raise SystemExit(main())
