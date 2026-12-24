"""The CLOSED list of warning codes this service may return in `warnings`.

Format of every warning:  "<code>"  or  "<code>:<subject>"  (subject = test name when relevant).
Rules agreed with the backend:
  * the backend ignores codes it does not know (so adding a code is NOT a breaking change);
  * removing a code or changing its meaning is breaking -> new API version (/v2).
"""

TYPE_MISMATCH = "type_mismatch"
NO_OBSERVATIONS = "no_observations"
VALUE_NOT_GROUNDED = "value_not_grounded"          # :<test name>
REF_RANGE_MISSING = "ref_range_missing"            # :<test name>
COMPARATOR_VALUE = "comparator_value"              # :<test name>   e.g. "<0.5"
IMPLAUSIBLE_VALUE = "implausible_value"            # :<test name>
REPORT_DATE_NOT_GROUNDED = "report_date_not_grounded"
FACILITY_NAME_NOT_GROUNDED = "facility_name_not_grounded"
FINDINGS_NOT_GROUNDED = "findings_not_grounded"
IMPRESSION_NOT_GROUNDED = "impression_not_grounded"
RADIOLOGY_METADATA_NOT_GROUNDED = "radiology_metadata_not_grounded"
EXAM_NAME_HINT_MISMATCH = "exam_name_hint_mismatch"
PROCEDURE_DATE_HINT_MISMATCH = "procedure_date_hint_mismatch"
BODY_PART_HINT_MISMATCH = "body_part_hint_mismatch"
LOW_QUALITY_SCORE = "low_quality_score"
ROWS_POSSIBLY_MISSING = "rows_possibly_missing"    # the text seems to hold more result rows than extracted

KNOWN_CODES = frozenset({
    TYPE_MISMATCH, NO_OBSERVATIONS, VALUE_NOT_GROUNDED, REF_RANGE_MISSING, COMPARATOR_VALUE,
    IMPLAUSIBLE_VALUE, REPORT_DATE_NOT_GROUNDED, FACILITY_NAME_NOT_GROUNDED,
    FINDINGS_NOT_GROUNDED, IMPRESSION_NOT_GROUNDED, RADIOLOGY_METADATA_NOT_GROUNDED,
    EXAM_NAME_HINT_MISMATCH, PROCEDURE_DATE_HINT_MISMATCH, BODY_PART_HINT_MISMATCH,
    LOW_QUALITY_SCORE, ROWS_POSSIBLY_MISSING,
})


def tag(code: str, subject: str | None = None) -> str:
    return f"{code}:{subject}" if subject else code


def code_of(warning: str) -> str:
    return warning.split(":", 1)[0]


def finalize(warnings: list[str]) -> list[str]:
    """De-duplicate while keeping order."""
    return list(dict.fromkeys(warnings))
