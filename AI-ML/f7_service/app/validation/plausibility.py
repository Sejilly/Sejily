"""Generic physical-plausibility checks (no medical reference values are invented here).

Only things that are impossible whatever the test is. Per-test limits belong to the
lab dictionary later. A hit adds an `implausible_value:<name>` warning; it does not
change `grounded`.
"""
import math

_MAX_MAGNITUDE = 1e9


def is_implausible(value_numeric: float | None, unit: str | None) -> bool:
    if value_numeric is None:
        return False
    if not math.isfinite(value_numeric) or abs(value_numeric) > _MAX_MAGNITUDE:
        return True
    if unit and unit.strip() == "%" and not 0 <= value_numeric <= 100:
        return True
    return False
