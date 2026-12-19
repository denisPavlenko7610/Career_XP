from __future__ import annotations

import argparse
import csv
from dataclasses import dataclass
from decimal import Decimal, InvalidOperation
import json
from pathlib import Path, PurePosixPath
import re
import sys


IDENTIFIER_PATTERN = re.compile(r"[a-z0-9_]+(?:\.[a-z0-9_]+)*\Z")
NUMERIC_SUFFIXES = (
	"minor",
	"minutes",
	"xp",
	"rank",
	"level",
	"count",
	"days",
	"bps",
	"energy",
	"satiety",
	"karma",
	"index",
	"rating",
	"gain",
	"cost",
	"target",
	"tier",
	"difficulty",
	"comfort",
	"price",
)
NON_NEGATIVE_SUFFIXES = (
	"minor",
	"minutes",
	"xp",
	"rank",
	"level",
	"count",
	"days",
	"bps",
	"gain",
	"cost",
	"rating",
	"index",
	"target",
	"tier",
	"difficulty",
	"comfort",
	"price",
)
DECIMAL_FIELDS = {"ratingPoints"}
RANGE_FIELDS = {
	"minimumEnergy": (Decimal("0"), Decimal("100")),
	"minimumSatiety": (Decimal("0"), Decimal("100")),
	"maximumSatiety": (Decimal("0"), Decimal("100")),
	"targetPcRating": (Decimal("1"), Decimal("120")),
	"minKarma": (Decimal("-100"), Decimal("100")),
	"maxKarma": (Decimal("-100"), Decimal("100")),
	"correctIndex": (Decimal("0"), Decimal("2")),
}
RANGE_PAIRS = {
	"Actions.csv": (("minimumSatiety", "maximumSatiety"),),
	"KarmaRanks.csv": (("minKarma", "maxKarma"),),
}
REFERENCE_TARGETS = {
	"Catalogs/Classic/Businesses.csv": {"requiredRankId": "Catalogs/Classic/CareerRanks.csv"},
	"Catalogs/Classic/CareerRanks.csv": {"requiredCourseId": "Catalogs/Classic/Courses.csv"},
	"Catalogs/Classic/Courses.csv": {"prerequisiteCourseId": "Catalogs/Classic/Courses.csv"},
	"Catalogs/Classic/Education.csv": {"prerequisiteId": "Catalogs/Classic/Education.csv"},
	"Catalogs/Classic/Gigs.csv": {
		"requiredRankId": "Catalogs/Classic/CareerRanks.csv",
		"requiredSoftwareId": "Catalogs/Classic/Software.csv",
	},
	"Catalogs/Eras.csv": {"nextEraId": "Catalogs/Eras.csv"},
	"Catalogs/Programmer/Perks.csv": {"requiredSkillId": "Catalogs/Programmer/Skills.csv"},
}
PROGRESSION_REFERENCE_FIELDS = {
	"prerequisiteCourseId",
	"prerequisiteId",
	"requiredCourseId",
	"requiredRankId",
	"requiredSoftwareId",
	"requiredSkillId",
	"prerequisiteRankId",
	"prerequisiteEquipmentId",
}
OPTIONAL_PROGRESSION_REFERENCE_TARGETS = {
	"Catalogs/Classic/CareerRanks.csv": {"prerequisiteRankId": "Catalogs/Classic/CareerRanks.csv"},
	"Catalogs/Classic/Equipment.csv": {"prerequisiteEquipmentId": "Catalogs/Classic/Equipment.csv"},
}
QUIZ_QUESTIONS_PATH = "Catalogs/Classic/QuizQuestions.csv"
QUIZ_REQUIRED_FIELDS = (
	"id",
	"difficulty",
	"questionKey",
	"optionAKey",
	"optionBKey",
	"optionCKey",
	"correctIndex",
	"explanationKey",
)
QUIZ_OPTION_FIELDS = ("optionAKey", "optionBKey", "optionCKey")
QUIZ_LOCALIZATION_FIELDS = ("en", "uk", "ru")


@dataclass(frozen=True)
class ValidationIssue:
	path: str
	line: int
	record_id: str
	field: str
	message: str

	def __str__(self) -> str:
		return f"{self.path}:{self.line}: {self.record_id}.{self.field}: {self.message}"


@dataclass(frozen=True)
class CsvRecord:
	line: int
	values: dict[str, str]


@dataclass(frozen=True)
class CsvTable:
	path: str
	headers: tuple[str, ...]
	records: tuple[CsvRecord, ...]


def _record_id(values: dict[str, str | None]) -> str:
	for field in ("id", "key", "path"):
		value = values.get(field)

		if value:
			return value

	return "<unknown>"


def _add_issue(issues: list[ValidationIssue], path: str, line: int, record_id: str, field: str, message: str) -> None:
	issues.append(ValidationIssue(path, line, record_id, field, message))


def _read_table(game_data_root: Path, relative_path: str, issues: list[ValidationIssue]) -> CsvTable | None:
	file_path = game_data_root.joinpath(*PurePosixPath(relative_path).parts)

	try:
		with file_path.open("r", encoding="utf-8-sig", newline="") as source:
			reader = csv.DictReader(source)
			headers = reader.fieldnames

			if not headers:
				_add_issue(issues, relative_path, 1, "<table>", "header", "missing CSV header")

				return None

			if any(not header or not header.strip() for header in headers):
				_add_issue(issues, relative_path, 1, "<table>", "header", "column names must not be empty")

				return None

			if len(set(headers)) != len(headers):
				_add_issue(issues, relative_path, 1, "<table>", "header", "column names must be unique")

				return None

			records: list[CsvRecord] = []

			for values in reader:
				line = reader.line_num
				record_id = _record_id(values)
				invalid_row = False

				if values.get(None):
					_add_issue(issues, relative_path, line, record_id, "<columns>", "row has more values than the header")
					invalid_row = True

				for header in headers:
					if values.get(header) is None:
						_add_issue(issues, relative_path, line, record_id, header, "row has fewer values than the header")
						invalid_row = True

				if all(value is None or value == "" for header, value in values.items() if header is not None):
					continue

				if invalid_row:
					continue

				record_values = {header: values[header] for header in headers}
				records.append(CsvRecord(line, record_values))

	except (OSError, UnicodeError, csv.Error) as exception:
		_add_issue(issues, relative_path, 1, "<table>", "csv", str(exception))

		return None

	return CsvTable(relative_path, tuple(headers), tuple(records))


def _manifest_integer(record: CsvRecord, path: str, field: str, issues: list[ValidationIssue], minimum: int) -> int | None:
	value = record.values[field]

	if not re.fullmatch(r"[0-9]+", value):
		_add_issue(issues, path, record.line, record.values.get("path", "<manifest>"), field, "must be a non-negative integer")

		return None

	parsed = int(value)

	if parsed < minimum:
		_add_issue(issues, path, record.line, record.values.get("path", "<manifest>"), field, "must be at least " + str(minimum))

		return None

	return parsed


def _is_numeric_field(path: str, field: str) -> bool:
	if path.startswith("Balance/") and field == "value":
		return True

	if field in DECIMAL_FIELDS:
		return True

	return field.lower().endswith(NUMERIC_SUFFIXES)


def _is_non_negative_field(field: str) -> bool:
	return field.lower().endswith(NON_NEGATIVE_SUFFIXES)


def _validate_numeric_fields(table: CsvTable, issues: list[ValidationIssue]) -> None:
	for record in table.records:
		for field, raw_value in record.values.items():
			if not _is_numeric_field(table.path, field) or not raw_value:
				continue

			value_text = raw_value.strip()
			is_integer = field not in DECIMAL_FIELDS and not (table.path.startswith("Balance/") and field == "value")

			if is_integer and not re.fullmatch(r"[+-]?[0-9]+", value_text):
				_add_issue(issues, table.path, record.line, _record_id(record.values), field, "must be an integer")

				continue

			try:
				value = Decimal(value_text)
			except InvalidOperation:
				_add_issue(issues, table.path, record.line, _record_id(record.values), field, "must be numeric")

				continue

			if not value.is_finite():
				_add_issue(issues, table.path, record.line, _record_id(record.values), field, "must be finite")

				continue

			if _is_non_negative_field(field) and value < 0:
				_add_issue(issues, table.path, record.line, _record_id(record.values), field, "must not be negative")

			bounds = RANGE_FIELDS.get(field)

			if bounds is not None and not bounds[0] <= value <= bounds[1]:
				_add_issue(issues, table.path, record.line, _record_id(record.values), field, "must be between " + str(bounds[0]) + " and " + str(bounds[1]))

		if table.path.startswith("Balance/"):
			unit = record.values.get("unit", "")
			value_text = record.values.get("value", "")

			if unit in ("minor", "minutes", "xp") and value_text:
				try:
					balance_value = Decimal(value_text.strip())
				except InvalidOperation:
					continue

				if balance_value < 0:
					_add_issue(issues, table.path, record.line, _record_id(record.values), "value", "must not be negative for unit " + unit)


def _validate_identifiers(table: CsvTable, issues: list[ValidationIssue]) -> set[str]:
	if table.path.startswith("Balance/"):
		return set()

	key_field = "key" if table.path == "Localization/Strings.csv" else "id"

	if key_field not in table.headers:
		if table.path.startswith("Catalogs/"):
			_add_issue(issues, table.path, 1, "<schema>", key_field, "required identifier column is missing")

		return set()

	identifiers: set[str] = set()
	seen_lines: dict[str, int] = {}
	validate_format = table.path.startswith("Catalogs/") or table.path == "Localization/Strings.csv"

	for record in table.records:
		identifier = record.values.get(key_field, "")

		if not identifier:
			_add_issue(issues, table.path, record.line, "<missing>", key_field, "must not be empty")

			continue

		if validate_format and not IDENTIFIER_PATTERN.fullmatch(identifier):
			_add_issue(issues, table.path, record.line, identifier, key_field, "must contain lowercase letters, digits, underscores and dot-separated segments")

		if identifier in seen_lines:
			_add_issue(issues, table.path, record.line, identifier, key_field, "duplicate identifier; first seen at line " + str(seen_lines[identifier]))
		else:
			seen_lines[identifier] = record.line

		identifiers.add(identifier)

	return identifiers


def _validate_range_pairs(table: CsvTable, issues: list[ValidationIssue]) -> None:
	for minimum_field, maximum_field in RANGE_PAIRS.get(PurePosixPath(table.path).name, ()):
		if minimum_field not in table.headers or maximum_field not in table.headers:
			continue

		for record in table.records:
			minimum_text = record.values.get(minimum_field, "")
			maximum_text = record.values.get(maximum_field, "")

			if not minimum_text or not maximum_text:
				continue

			try:
				minimum = Decimal(minimum_text.strip())
				maximum = Decimal(maximum_text.strip())
			except InvalidOperation:
				continue

			if minimum > maximum:
				_add_issue(issues, table.path, record.line, _record_id(record.values), maximum_field, "must not be below " + minimum_field)


def _validate_references(tables: dict[str, CsvTable], identifiers: dict[str, set[str]], issues: list[ValidationIssue]) -> None:
	for source_path, fields in REFERENCE_TARGETS.items():
		source = tables.get(source_path)

		if source is None:
			continue

		for field, target_path in fields.items():
			if field not in source.headers:
				_add_issue(issues, source_path, 1, "<schema>", field, "required reference column is missing")

				continue

			target = tables.get(target_path)

			if target is None:
				_add_issue(issues, source_path, 1, "<schema>", field, "target table is missing from CatalogManifest.csv: " + target_path)

				continue

			target_identifiers = identifiers.get(target_path, set())

			for record in source.records:
				reference = record.values.get(field, "")

				if reference and reference not in target_identifiers:
					_add_issue(issues, source_path, record.line, _record_id(record.values), field, "unknown reference " + reference)


def _validate_progression_graph(tables: dict[str, CsvTable], identifiers: dict[str, set[str]], issues: list[ValidationIssue]) -> None:
	references: dict[str, dict[str, str]] = {}

	for source_path, fields in REFERENCE_TARGETS.items():
		progression_fields = {field: target_path for field, target_path in fields.items() if field in PROGRESSION_REFERENCE_FIELDS}

		if progression_fields:
			references[source_path] = progression_fields

	for source_path, fields in OPTIONAL_PROGRESSION_REFERENCE_TARGETS.items():
		references.setdefault(source_path, {}).update(fields)

	graph_paths = set(references)

	for fields in references.values():
		graph_paths.update(fields.values())

	graph: dict[tuple[str, str], list[tuple[tuple[str, str], CsvRecord, str]]] = {}

	for path in graph_paths:
		table = tables.get(path)

		if table is None:
			continue

		for record in table.records:
			identifier = record.values.get("id", "")

			if identifier:
				graph.setdefault((path, identifier), [])

	for source_path, fields in references.items():
		source = tables.get(source_path)

		if source is None:
			continue

		for field, target_path in fields.items():
			if field not in source.headers:
				continue

			target = tables.get(target_path)

			if target is None:
				if field in OPTIONAL_PROGRESSION_REFERENCE_TARGETS.get(source_path, {}):
					_add_issue(issues, source_path, 1, "<schema>", field, "target table is missing from CatalogManifest.csv: " + target_path)

				continue

			target_identifiers = identifiers.get(target_path, set())

			for record in source.records:
				reference = record.values.get(field, "")

				if not reference:
					continue

				source_id = record.values.get("id", "")

				if not source_id:
					continue

				if reference not in target_identifiers:
					if field in OPTIONAL_PROGRESSION_REFERENCE_TARGETS.get(source_path, {}):
						_add_issue(issues, source_path, record.line, source_id, field, "unknown reference " + reference)

					continue

				source_node = (source_path, source_id)
				target_node = (target_path, reference)
				graph.setdefault(source_node, []).append((target_node, record, field))
				graph.setdefault(target_node, [])

	states: dict[tuple[str, str], int] = {}
	reachable: dict[tuple[str, str], bool] = {}
	active_path: list[tuple[str, str]] = []

	def visit(node: tuple[str, str]) -> bool:
		if states.get(node) == 2:
			return reachable[node]

		states[node] = 1
		active_path.append(node)
		node_reachable = True

		for target_node, record, field in sorted(graph[node], key=lambda edge: (edge[0], edge[2])):
			if states.get(target_node) == 1:
				cycle_start = active_path.index(target_node)
				cycle_nodes = active_path[cycle_start:] + [target_node]
				cycle = " -> ".join(path + "#" + identifier for path, identifier in cycle_nodes)

				_add_issue(issues, node[0], record.line, _record_id(record.values), field, "dependency cycle: " + cycle)
				node_reachable = False

			elif not visit(target_node):
				_add_issue(issues, node[0], record.line, _record_id(record.values), field, "depends on unreachable requirement " + target_node[1])
				node_reachable = False

		active_path.pop()
		states[node] = 2
		reachable[node] = node_reachable

		return node_reachable

	for node in sorted(graph):
		if states.get(node, 0) == 0:
			visit(node)


def _validate_localization_references(tables: dict[str, CsvTable], issues: list[ValidationIssue]) -> None:
	localization = tables.get("Localization/Strings.csv")
	localization_keys = set()

	if localization is not None:
		if "key" not in localization.headers:
			_add_issue(issues, localization.path, 1, "<schema>", "key", "required localization key column is missing")
		else:
			localization_keys = {record.values.get("key", "") for record in localization.records}

	for table in tables.values():
		if table.path.startswith("Localization/"):
			continue

		for record in table.records:
			for field, value in record.values.items():
				if not field.lower().endswith("key") or not value:
					continue

				if localization is None:
					_add_issue(issues, table.path, record.line, _record_id(record.values), field, "Localization/Strings.csv is missing from CatalogManifest.csv")
				elif value not in localization_keys:
					_add_issue(issues, table.path, record.line, _record_id(record.values), field, "unknown localization key " + value)


def _validate_quiz_questions(tables: dict[str, CsvTable], issues: list[ValidationIssue]) -> None:
	table = tables.get(QUIZ_QUESTIONS_PATH)

	if table is None:
		return

	missing_fields = set(QUIZ_REQUIRED_FIELDS).difference(table.headers)

	for field in sorted(missing_fields):
		_add_issue(issues, table.path, 1, "<schema>", field, "required column is missing")

	if missing_fields:
		return

	if len(table.records) < 30:
		_add_issue(issues, table.path, 1, "<catalog>", "id", "must contain at least 30 question(s)")

	localization = tables.get("Localization/Strings.csv")
	localizations: dict[str, CsvRecord] = {}

	if localization is not None:
		for locale in QUIZ_LOCALIZATION_FIELDS:
			if locale not in localization.headers:
				_add_issue(issues, localization.path, 1, "<schema>", locale, "required column is missing for quiz localization")

		for record in localization.records:
			key = record.values.get("key", "")

			if key:
				localizations.setdefault(key, record)

	difficulty_counts = {1: 0, 2: 0, 3: 0}

	for record in table.records:
		record_id = _record_id(record.values)
		difficulty_value = record.values["difficulty"]

		if not re.fullmatch(r"[1-3]", difficulty_value):
			_add_issue(issues, table.path, record.line, record_id, "difficulty", "must be 1, 2, or 3")
		else:
			difficulty_counts[int(difficulty_value)] += 1

		correct_index = record.values["correctIndex"]

		if not re.fullmatch(r"[0-2]", correct_index):
			_add_issue(issues, table.path, record.line, record_id, "correctIndex", "must be between 0 and 2")

		localization_fields = ("questionKey", *QUIZ_OPTION_FIELDS, "explanationKey")

		for field in localization_fields:
			key = record.values[field]

			if not key:
				_add_issue(issues, table.path, record.line, record_id, field, "must not be empty")

				continue

			localized_record = localizations.get(key)

			if localized_record is None:
				continue

			for locale in QUIZ_LOCALIZATION_FIELDS:
				localized_text = localized_record.values.get(locale, "").strip()

				if not localized_text:
					_add_issue(issues, table.path, record.line, record_id, field, "must have a non-empty " + locale + " translation")

		for locale in QUIZ_LOCALIZATION_FIELDS:
			seen_options: set[str] = set()

			for field in QUIZ_OPTION_FIELDS:
				key = record.values[field]
				localized_record = localizations.get(key)

				if localized_record is None:
					continue

				localized_text = localized_record.values.get(locale, "").strip().casefold()

				if localized_text and localized_text in seen_options:
					_add_issue(issues, table.path, record.line, record_id, field, "duplicate answer option text in " + locale)
				else:
					seen_options.add(localized_text)

	for difficulty, count in difficulty_counts.items():
		if count < 10:
			_add_issue(issues, table.path, 1, "<catalog>", "difficulty", "difficulty " + str(difficulty) + " must have at least 10 question(s)")


def _manifest_path(value: str) -> str | None:
	if not value or "\\" in value or ":" in value or value.startswith("/"):
		return None

	parts = value.split("/")

	if any(part in ("", ".", "..") for part in parts) or not value.lower().endswith(".csv"):
		return None

	return PurePosixPath(value).as_posix()


def _validate_content_version(tables: dict[str, CsvTable], issues: list[ValidationIssue]) -> None:
	table = tables.get("ContentVersion.csv")

	if table is None:
		_add_issue(issues, "ContentVersion.csv", 1, "<content>", "contentVersion", "required version table is missing from CatalogManifest.csv")

		return

	if table.headers != ("contentVersion",):
		_add_issue(issues, table.path, 1, "<content>", "contentVersion", "table must contain only the contentVersion column")

		return

	if len(table.records) != 1:
		_add_issue(issues, table.path, 1, "<content>", "contentVersion", "table must contain exactly one version")

		return

	record = table.records[0]
	value = record.values["contentVersion"]

	if not re.fullmatch(r"[0-9]+", value) or int(value) < 1:
		_add_issue(issues, table.path, record.line, "<content>", "contentVersion", "must be a positive integer")


def _read_content_version(game_data_root: Path) -> int:
	issues: list[ValidationIssue] = []
	table = _read_table(game_data_root.resolve(), "ContentVersion.csv", issues)

	if table is None or table.headers != ("contentVersion",) or len(table.records) != 1:
		raise ValueError("Invalid ContentVersion.csv")

	value = table.records[0].values["contentVersion"]

	if not re.fullmatch(r"[0-9]+", value) or int(value) < 1:
		raise ValueError("ContentVersion.csv must contain one positive integer")

	return int(value)


def _read_content_ids(game_data_root: Path) -> dict[str, set[str]]:
	root = game_data_root.resolve()
	issues: list[ValidationIssue] = []
	manifest = _read_table(root, "CatalogManifest.csv", issues)

	if manifest is None:
		raise ValueError("Invalid CatalogManifest.csv")

	content_ids: dict[str, set[str]] = {}

	for entry in manifest.records:
		path = _manifest_path(entry.values.get("path", ""))

		if path is None or path == "ContentVersion.csv" or path.startswith("Balance/"):
			continue

		table = _read_table(root, path, issues)

		if table is None:
			continue

		if path == "Localization/Strings.csv":
			identifiers = {record.values.get("key", "") for record in table.records if record.values.get("key", "")}
		else:
			identifiers = {record.values.get("id", "") for record in table.records if record.values.get("id", "")}

		if identifiers:
			content_ids[path] = identifiers

	definitions_root = root / "Definitions"

	if definitions_root.is_dir():
		for file_path in sorted(definitions_root.rglob("*.json")):
			try:
				document = json.loads(file_path.read_text(encoding="utf-8"))
			except json.JSONDecodeError:
				raise ValueError("Invalid " + file_path.name)

			identifiers = set()

			for value in document.values():
				if isinstance(value, list):
					identifiers.update(item["id"] for item in value if isinstance(item, dict) and isinstance(item.get("id"), str))

			if identifiers:
				content_ids[file_path.relative_to(root).as_posix()] = identifiers

	return content_ids


def compare_content_ids(current_game_data: Path, baseline_game_data: Path) -> dict[str, object]:
	current_version = _read_content_version(current_game_data)
	baseline_version = _read_content_version(baseline_game_data)
	current_ids = _read_content_ids(current_game_data)
	baseline_ids = _read_content_ids(baseline_game_data)
	changes: list[dict[str, object]] = []

	for path in sorted(set(current_ids).union(baseline_ids)):
		current_table_ids = current_ids.get(path, set())
		baseline_table_ids = baseline_ids.get(path, set())
		added_ids = sorted(current_table_ids.difference(baseline_table_ids))
		removed_ids = sorted(baseline_table_ids.difference(current_table_ids))

		if added_ids or removed_ids:
			changes.append({
				"path": path,
				"addedIds": added_ids,
				"removedIds": removed_ids,
				"migrationRequired": bool(removed_ids),
			})

	return {
		"baselineContentVersion": baseline_version,
		"currentContentVersion": current_version,
		"contentVersionAdvanced": current_version > baseline_version,
		"changes": changes,
		"migrationRequired": any(bool(change["migrationRequired"]) for change in changes),
	}


def _validate_definitions(root: Path, tables: dict[str, CsvTable], identifiers: dict[str, set[str]], issues: list[ValidationIssue]) -> None:
	definitions_root = root / "Definitions"

	if not definitions_root.is_dir():
		return

	localization = tables.get("Localization/Strings.csv")
	localization_keys = {record.values.get("key", "") for record in localization.records} if localization is not None else set()
	equipment_ids = identifiers.get("Catalogs/Classic/Equipment.csv", set())

	for file_path in sorted(definitions_root.rglob("*.json")):
		relative_path = file_path.relative_to(root).as_posix()

		try:
			document = json.loads(file_path.read_text(encoding="utf-8"))
		except json.JSONDecodeError as error:
			_add_issue(issues, relative_path, error.lineno, "<json>", "$", "invalid JSON: " + error.msg)

			continue

		if not isinstance(document, dict) or document.get("schemaVersion") != 1:
			_add_issue(issues, relative_path, 1, "<schema>", "schemaVersion", "must be 1")

			continue

		if relative_path.endswith("/PcPresets.json"):
			_validate_pc_presets(relative_path, document.get("presets"), equipment_ids, localization_keys, issues)


def _validate_pc_presets(path: str, presets: object, equipment_ids: set[str], localization_keys: set[str], issues: list[ValidationIssue]) -> None:
	if not isinstance(presets, list):
		_add_issue(issues, path, 1, "<schema>", "presets", "must be an array")

		return

	seen: set[str] = set()

	for index, preset in enumerate(presets):
		where = "presets[" + str(index) + "]"

		if not isinstance(preset, dict):
			_add_issue(issues, path, 1, where, "$", "must be an object")

			continue

		preset_id = preset.get("id")
		record_id = preset_id if isinstance(preset_id, str) and preset_id else where

		if not isinstance(preset_id, str) or not IDENTIFIER_PATTERN.match(preset_id):
			_add_issue(issues, path, 1, record_id, "id", "must be a lowercase dotted identifier")
		elif preset_id in seen:
			_add_issue(issues, path, 1, record_id, "id", "duplicate id")
		else:
			seen.add(preset_id)

		name_key = preset.get("nameKey")

		if not isinstance(name_key, str) or name_key not in localization_keys:
			_add_issue(issues, path, 1, record_id, "nameKey", "unknown localization key " + str(name_key))

		for field in ("tier", "expectedPriceMinor", "expectedRating"):
			value = preset.get(field)
			minimum = 1 if field == "tier" else 0

			if isinstance(value, bool) or not isinstance(value, int) or value < minimum:
				_add_issue(issues, path, 1, record_id, field, "must be an integer of at least " + str(minimum))

		equipment = preset.get("equipment")

		if not isinstance(equipment, list) or not equipment:
			_add_issue(issues, path, 1, record_id, "equipment", "must list at least one item")

			continue

		seen_equipment: set[str] = set()

		for item in equipment:
			if isinstance(item, str) and item in seen_equipment:
				_add_issue(issues, path, 1, record_id, "equipment", "duplicate " + item)
			elif not isinstance(item, str) or item not in equipment_ids:
				_add_issue(issues, path, 1, record_id, "equipment", "unknown equipment " + str(item))

			if isinstance(item, str):
				seen_equipment.add(item)


def validate_game_data(game_data_root: Path) -> list[ValidationIssue]:
	root = game_data_root.resolve()
	issues: list[ValidationIssue] = []
	manifest_path = "CatalogManifest.csv"
	manifest = _read_table(root, manifest_path, issues)

	if manifest is None:
		return issues

	required_manifest_columns = {"path", "rowCount", "schemaVersion", "status"}
	missing_manifest_columns = required_manifest_columns.difference(manifest.headers)

	for field in sorted(missing_manifest_columns):
		_add_issue(issues, manifest_path, 1, "<manifest>", field, "required column is missing")

	if missing_manifest_columns:
		return issues

	tables: dict[str, CsvTable] = {}
	listed_paths: set[str] = set()

	for entry in manifest.records:
		entry_path = entry.values.get("path", "")
		relative_path = _manifest_path(entry_path)

		if relative_path is None:
			_add_issue(issues, manifest_path, entry.line, entry_path or "<missing>", "path", "must be a relative CSV path inside GameData")

			continue

		if relative_path in listed_paths:
			_add_issue(issues, manifest_path, entry.line, relative_path, "path", "duplicate manifest path")

			continue

		listed_paths.add(relative_path)
		row_count = _manifest_integer(entry, manifest_path, "rowCount", issues, 0)
		_manifest_integer(entry, manifest_path, "schemaVersion", issues, 1)
		table = _read_table(root, relative_path, issues)

		if table is None:
			continue

		tables[relative_path] = table

		if row_count is not None and len(table.records) != row_count:
			_add_issue(issues, manifest_path, entry.line, relative_path, "rowCount", "declares " + str(row_count) + " rows, found " + str(len(table.records)))

	for file_path in root.rglob("*.csv"):
		relative_path = file_path.relative_to(root).as_posix()

		if relative_path != manifest_path and relative_path not in listed_paths:
			_add_issue(issues, relative_path, 1, "<manifest>", "path", "CSV file is not listed in CatalogManifest.csv")

	identifiers: dict[str, set[str]] = {}

	for table in tables.values():
		identifiers[table.path] = _validate_identifiers(table, issues)
		_validate_numeric_fields(table, issues)
		_validate_range_pairs(table, issues)

	_validate_references(tables, identifiers, issues)
	_validate_progression_graph(tables, identifiers, issues)
	_validate_localization_references(tables, issues)
	_validate_quiz_questions(tables, issues)
	_validate_definitions(root, tables, identifiers, issues)
	_validate_content_version(tables, issues)

	return sorted(issues, key=lambda issue: (issue.path, issue.line, issue.field, issue.record_id))


def main(arguments: list[str] | None = None) -> int:
	project_root = Path(__file__).resolve().parents[1]
	default_game_data = project_root / "Assets" / "_Project" / "Content" / "GameData"
	parser = argparse.ArgumentParser(description="Validate Career XP CSV GameData.")
	parser.add_argument("--game-data", type=Path, default=default_game_data)
	parser.add_argument("--compare-to", type=Path, help="Compare stable IDs with a previous GameData folder.")
	options = parser.parse_args(arguments)
	issues = validate_game_data(options.game_data)

	if issues:
		for issue in issues:
			print(str(issue), file=sys.stderr)

		print("GameData validation failed: " + str(len(issues)) + " issue(s).", file=sys.stderr)

		return 1

	if options.compare_to is not None:
		baseline_issues = validate_game_data(options.compare_to)

		if baseline_issues:
			for issue in baseline_issues:
				print("baseline " + str(issue), file=sys.stderr)

			print("Baseline GameData validation failed: " + str(len(baseline_issues)) + " issue(s).", file=sys.stderr)

			return 1

		print(json.dumps(compare_content_ids(options.game_data, options.compare_to), indent=2))

		return 0

	print("GameData validation passed.")

	return 0


if __name__ == "__main__":
	sys.exit(main())