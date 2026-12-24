"""Build the legacy release archive without publishing anything."""
from pathlib import Path
import hashlib
import zipfile

root = Path(__file__).resolve().parent
source = root / "poco_start.py"
checksum = hashlib.sha256(source.read_bytes()).hexdigest()
checksum_path = root / "poco_start.py.sha256"
checksum_path.write_text(f"{checksum}  poco_start.py\n", encoding="ascii")
with zipfile.ZipFile(root / "Poco_Release.zip", "w", zipfile.ZIP_DEFLATED) as archive:
    archive.write(source, source.name)
    archive.write(checksum_path, checksum_path.name)
print("Built Poco_Release.zip")
