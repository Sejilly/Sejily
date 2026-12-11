"""Detect the REAL file type from magic bytes (not from the extension)."""

_SIGNATURES: tuple[tuple[bytes, str], ...] = (
    (b"%PDF-", "pdf"),
    (b"\xff\xd8\xff", "jpg"),
    (b"\x89PNG\r\n\x1a\n", "png"),
)


def detect_file_kind(data: bytes) -> str | None:
    """Return "pdf" / "jpg" / "png" from the first bytes, or None if unknown."""
    for signature, kind in _SIGNATURES:
        if data.startswith(signature):
            return kind
    return None


def is_allowed(data: bytes, allowed_kinds: list[str]) -> bool:
    """True if the real type of `data` is in the allowed list (from config)."""
    kind = detect_file_kind(data)
    return kind is not None and kind in {k.lower() for k in allowed_kinds}
