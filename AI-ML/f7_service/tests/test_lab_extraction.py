from app.extraction.lab import build_observation, compute_flag, parse_ref_range
from app.extraction.schemas import RawObservation


def test_flags_and_ranges_are_conservative():
    assert parse_ref_range("12 - 16") == (12.0, 16.0)
    assert compute_flag(10.2, None, "12 - 16", 12, 16) == "low"
    assert compute_flag(14, None, "12 - 16", 12, 16) == "normal"
    assert compute_flag(None, None, None, None, None) == "undetermined"


def test_grounding_requires_name_value_and_unit_in_same_row():
    raw = RawObservation(name_original="Hb", value_raw="١٠٫٢", unit_original="g/dL", ref_range_text="12 - 16")
    obs = build_observation(raw, "Hb 10.2 g/dL 12 - 16")
    assert obs.grounded is True and obs.value_numeric == 10.2
    assert build_observation(raw, "Hb 10.2\nOther 10.2 g/dL").grounded is False
