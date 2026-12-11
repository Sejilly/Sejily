"""Detect the REAL file type from magic bytes (never trust the extension)."""

_SIGNATURES: dict[str, bytes] = {
    "pdf": b"%PDF-",
    "png": b"\x89PNG\r\n\x1a\n",
    "jpg": b"\xff\xd8\xff",
}


def detect_file_type(data: bytes) -> str | None:
    """Return 'pdf' | 'png' | 'jpg', or None if the bytes match nothing known."""
    for name, signature in _SIGNATURES.items():
        if data.startswith(signature):
            return name
    return None