import csv
import io
from pathlib import Path
import sys
import tempfile
import unittest


PROJECT_ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(PROJECT_ROOT / "Tools"))

from validate_gamedata import compare_content_ids, validate_game_data


class ValidateGameDataTests(unittest.TestCase):
	def _write_game_data(self, root: Path, files: dict[str, str], add_content_version: bool = True) -> None:
		game_data_files = dict(files)

		if add_content_version:
			game_data_files.setdefault("ContentVersion.csv", "contentVersion\n1\n")

		manifest = io.StringIO(newline="")
		writer = csv.writer(manifest, lineterminator="\n")
		writer.writerow(("path", "rowCount", "schemaVersion", "status"))

		for relative_path, content in game_data_files.items():
			file_path = root.joinpath(*relative_path.split("/"))
			file_path.parent.mkdir(parents=True, exist_ok=True)
			file_path.write_text(content, encoding="utf-8", newline="")
			row_count = sum(1 for _ in csv.reader(io.StringIO(content))) - 1
			writer.writerow((relative_path, row_count, 1, "draft"))

		(root / "CatalogManifest.csv").write_text(manifest.getvalue(), encoding="utf-8", newline="")

	def _with_temporary_game_data(self, files: dict[str, str], action, add_content_version: bool = True, definitions: dict[str, str] | None = None) -> None:
		with tempfile.TemporaryDirectory() as temporary_directory:
			root = Path(temporary_directory)
			self._write_game_data(root, files, add_content_version)

			for relative_path, content in (definitions or {}).items():
				file_path = root.joinpath(*relative_path.split("/"))
				file_path.parent.mkdir(parents=True, exist_ok=True)
				file_path.write_text(content, encoding="utf-8", newline="")

			action(validate_game_data(root))

	def test_project_game_data_passes_validation(self) -> None:
		game_data = PROJECT_ROOT / "Assets" / "_Project" / "Content" / "GameData"
		issues = validate_game_data(game_data)

		self.assertEqual([], [str(issue) for issue in issues])

	def test_content_version_is_required(self) -> None:
		files = {
			"Catalogs/Classic/Actions.csv": "id\nclassic.action.start\n",
		}

		def assert_issues(issues) -> None:
			self.assertIn("ContentVersion.csv", "\n".join(str(issue) for issue in issues))

		self._with_temporary_game_data(files, assert_issues, add_content_version=False)

	def test_content_version_must_be_positive(self) -> None:
		files = {
			"ContentVersion.csv": "contentVersion\n0\n",
		}

		def assert_issues(issues) -> None:
			self.assertIn("contentVersion", "\n".join(str(issue) for issue in issues))

		self._with_temporary_game_data(files, assert_issues)

	def test_price_change_does_not_require_id_migration(self) -> None:
		with tempfile.TemporaryDirectory() as temporary_directory:
			baseline = Path(temporary_directory) / "baseline"
			current = Path(temporary_directory) / "current"
			baseline.mkdir()
			current.mkdir()
			self._write_game_data(baseline, {
				"ContentVersion.csv": "contentVersion\n1\n",
				"Catalogs/Classic/Actions.csv": "id,costMinor\nclassic.action.study,100\n",
			})
			self._write_game_data(current, {
				"ContentVersion.csv": "contentVersion\n2\n",
				"Catalogs/Classic/Actions.csv": "id,costMinor\nclassic.action.study,200\n",
			})
			self.assertEqual([], validate_game_data(baseline))
			self.assertEqual([], validate_game_data(current))

			report = compare_content_ids(current, baseline)

			self.assertEqual(1, report["baselineContentVersion"])
			self.assertEqual(2, report["currentContentVersion"])
			self.assertTrue(report["contentVersionAdvanced"])
			self.assertEqual([], report["changes"])
			self.assertFalse(report["migrationRequired"])

	def test_removed_id_is_reported_as_migration(self) -> None:
		with tempfile.TemporaryDirectory() as temporary_directory:
			baseline = Path(temporary_directory) / "baseline"
			current = Path(temporary_directory) / "current"
			baseline.mkdir()
			current.mkdir()
			self._write_game_data(baseline, {
				"ContentVersion.csv": "contentVersion\n1\n",
				"Catalogs/Classic/Actions.csv": "id\nclassic.action.keep\nclassic.action.removed\n",
			})
			self._write_game_data(current, {
				"ContentVersion.csv": "contentVersion\n2\n",
				"Catalogs/Classic/Actions.csv": "id\nclassic.action.keep\nclassic.action.added\n",
			})

			report = compare_content_ids(current, baseline)
			change = report["changes"][0]

			self.assertEqual("Catalogs/Classic/Actions.csv", change["path"])
			self.assertEqual(["classic.action.added"], change["addedIds"])
			self.assertEqual(["classic.action.removed"], change["removedIds"])
			self.assertTrue(change["migrationRequired"])
			self.assertTrue(report["migrationRequired"])

	def test_action_stat_boundaries_are_accepted(self) -> None:
		files = {
			"Catalogs/Classic/Actions.csv": "id,nameKey,durationMinutes,costMinor,minimumEnergy,minimumSatiety,maximumSatiety,rewardXp,energyDelta,satietyDelta,cooldownMinutes,handlerId,targetPcRating\n"
			"classic.action.boundary,classic.action.boundary.name,0,0,0,100,100,0,-5,0,0,always,120\n",
			"Localization/Strings.csv": "key,en,uk,ru\nclassic.action.boundary.name,Boundary,Boundary,Boundary\n",
		}

		self._with_temporary_game_data(files, lambda issues: self.assertEqual([], issues))

	def test_target_pc_rating_outside_supported_range_reports_action_field(self) -> None:
		files = {
			"Catalogs/Classic/Actions.csv": "id,targetPcRating\n"
			"classic.action.low,0\n"
			"classic.action.high,121\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.action.low.targetPcRating", messages)
			self.assertIn("classic.action.high.targetPcRating", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_duplicate_id_negative_values_and_invalid_ranges_report_id_and_field(self) -> None:
		files = {
			"Catalogs/Classic/Actions.csv": "id,nameKey,durationMinutes,costMinor,minimumEnergy,minimumSatiety,maximumSatiety,rewardXp,energyDelta,satietyDelta,cooldownMinutes,handlerId\n"
			"classic.action.invalid,classic.action.invalid.name,60,0,0,10,,0,0,0,0,always\n"
			"classic.action.invalid,classic.action.invalid.name,-1,-5,101,20,19,0,0,0,0,always\n",
			"Localization/Strings.csv": "key,en,uk,ru\nclassic.action.invalid.name,Invalid,Invalid,Invalid\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.action.invalid.id", messages)
			self.assertIn("classic.action.invalid.durationMinutes", messages)
			self.assertIn("classic.action.invalid.costMinor", messages)
			self.assertIn("classic.action.invalid.minimumEnergy", messages)
			self.assertIn("classic.action.invalid.maximumSatiety", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_unknown_reference_reports_record_and_field(self) -> None:
		files = {
			"Catalogs/Classic/CareerRanks.csv": "id,nameKey,rank,xpRequired,payMinorPerHour,minPcRating,requiredCourseId,minKarma,tournamentWinsRequired\n"
			"classic.rank.01,classic.rank.01.name,1,0,800,10,,-100,0\n",
			"Catalogs/Classic/Courses.csv": "id,nameKey,costMinor,durationMinutes,rewardXp,prerequisiteCourseId,blockMinutes\n"
			"classic.course.01,classic.course.01.name,0,60,0,,60\n",
			"Catalogs/Classic/Gigs.csv": "id,nameKey,durationMinutes,rewardMinor,rewardXp,energyCost,requiredRankId,minPcRating,requiredSoftwareId\n"
			"classic.gig.01,classic.gig.01.name,60,1200,10,8,classic.rank.missing,10,\n",
			"Catalogs/Classic/Software.csv": "id,nameKey,priceMinor\nclassic.software.ide,classic.software.ide.name,6000\n",
			"Localization/Strings.csv": "key,en,uk,ru\n"
			"classic.rank.01.name,Rank,Rank,Rank\n"
			"classic.course.01.name,Course,Course,Course\n"
			"classic.gig.01.name,Gig,Gig,Gig\n"
			"classic.software.ide.name,Software,Software,Software\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.gig.01.requiredRankId", messages)
			self.assertIn("unknown reference classic.rank.missing", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_unknown_localization_key_is_refused(self) -> None:
		files = {
			"Catalogs/Classic/Software.csv": "id,nameKey,priceMinor\nclassic.software.ide,classic.missing.name,6000\n",
			"Localization/Strings.csv": "key,en,uk,ru\nclassic.known.name,Known,Known,Known\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.software.ide.nameKey", messages)
			self.assertIn("unknown localization key classic.missing.name", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_unknown_era_reference_is_refused(self) -> None:
		files = {
			"Catalogs/Eras.csv": "id,nameKey,calendarId,economyModelId,themeId,nextEraId,releaseGate,eligibleForRandomStart,fictional\n"
			"stone_age,stone_age.name,season,barter,stone_age,missing_era,D1,true,false\n",
			"Localization/Strings.csv": "key,en,uk,ru\nstone_age.name,Stone age,Stone age,Stone age\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("stone_age.nextEraId", messages)
			self.assertIn("unknown reference missing_era", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_progression_graph_accepts_rooted_course_rank_and_equipment_chains(self) -> None:
		files = {
			"Catalogs/Classic/Courses.csv": "id,prerequisiteCourseId\n"
			"classic.course.basics,\n"
			"classic.course.csharp,classic.course.basics\n",
			"Catalogs/Classic/CareerRanks.csv": "id,requiredCourseId,prerequisiteRankId\n"
			"classic.rank.01,classic.course.basics,\n"
			"classic.rank.02,classic.course.csharp,classic.rank.01\n",
			"Catalogs/Classic/Businesses.csv": "id,requiredRankId\nclassic.business.01,classic.rank.02\n",
			"Catalogs/Classic/Equipment.csv": "id,prerequisiteEquipmentId\n"
			"classic.pc.cpu.1,\n"
			"classic.pc.cpu.2,classic.pc.cpu.1\n",
		}

		self._with_temporary_game_data(files, lambda issues: self.assertEqual([], issues))

	def test_progression_graph_refuses_cycles_and_dependents_without_root_path(self) -> None:
		files = {
			"Catalogs/Classic/Courses.csv": "id,prerequisiteCourseId\n"
			"classic.course.a,classic.course.b\n"
			"classic.course.b,classic.course.a\n"
			"classic.course.blocked,classic.course.a\n",
			"Catalogs/Classic/CareerRanks.csv": "id,requiredCourseId,prerequisiteRankId\n"
			"classic.rank.01,classic.course.a,classic.rank.02\n"
			"classic.rank.02,classic.course.b,classic.rank.01\n",
			"Catalogs/Classic/Businesses.csv": "id,requiredRankId\nclassic.business.01,classic.rank.01\n",
			"Catalogs/Classic/Equipment.csv": "id,prerequisiteEquipmentId\n"
			"classic.pc.cpu.1,classic.pc.cpu.2\n"
			"classic.pc.cpu.2,classic.pc.cpu.1\n"
			"classic.pc.cpu.3,classic.pc.cpu.1\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("dependency cycle", messages)
			self.assertIn("Catalogs/Classic/Courses.csv", messages)
			self.assertIn("Catalogs/Classic/CareerRanks.csv", messages)
			self.assertIn("Catalogs/Classic/Equipment.csv", messages)
			self.assertIn("classic.course.blocked.prerequisiteCourseId", messages)
			self.assertIn("classic.business.01.requiredRankId", messages)
			self.assertIn("classic.pc.cpu.3.prerequisiteEquipmentId", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_progression_graph_refuses_unknown_optional_equipment_requirement(self) -> None:
		files = {
			"Catalogs/Classic/Equipment.csv": "id,prerequisiteEquipmentId\n"
			"classic.pc.cpu.1,classic.pc.cpu.missing\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.pc.cpu.1.prerequisiteEquipmentId", messages)
			self.assertIn("unknown reference classic.pc.cpu.missing", messages)

		self._with_temporary_game_data(files, assert_issues)

	PRESET_FILES = {
		"Catalogs/Classic/Equipment.csv": "id,nameKey,slot,tier,priceMinor,ratingPoints\nclassic.pc.cpu.1,classic.pc.cpu.1.name,cpu,1,0,2.5\nclassic.pc.gpu.1,classic.pc.gpu.1.name,gpu,1,0,2.5\n",
		"Localization/Strings.csv": "key,en,uk,ru\nclassic.pc.cpu.1.name,a,a,a\nclassic.pc.gpu.1.name,a,a,a\nclassic.preset.1.name,a,a,a\n",
	}

	def test_pc_preset_json_with_valid_nested_values_passes(self) -> None:
		definitions = {"Definitions/Classic/PcPresets.json": '{"schemaVersion":1,"presets":[{"id":"classic.preset.1","nameKey":"classic.preset.1.name","tier":1,"expectedPriceMinor":0,"expectedRating":10,"equipment":["classic.pc.cpu.1","classic.pc.gpu.1"]}]}'}

		self._with_temporary_game_data(self.PRESET_FILES, lambda issues: self.assertEqual([], issues), definitions=definitions)

	def test_pc_preset_json_reports_unknown_duplicate_and_empty_equipment(self) -> None:
		definitions = {"Definitions/Classic/PcPresets.json": '{"schemaVersion":1,"presets":[{"id":"classic.preset.1","nameKey":"classic.preset.1.name","tier":0,"expectedPriceMinor":-1,"expectedRating":10,"equipment":["classic.pc.cpu.1","classic.pc.cpu.1","classic.pc.cpu.9"]},{"id":"classic.preset.1","nameKey":"classic.missing","tier":1,"expectedPriceMinor":0,"expectedRating":0,"equipment":[]}]}'}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.preset.1.tier", messages)
			self.assertIn("classic.preset.1.expectedPriceMinor", messages)
			self.assertIn("duplicate classic.pc.cpu.1", messages)
			self.assertIn("unknown equipment classic.pc.cpu.9", messages)
			self.assertIn("duplicate id", messages)
			self.assertIn("unknown localization key classic.missing", messages)
			self.assertIn("must list at least one item", messages)

		self._with_temporary_game_data(self.PRESET_FILES, assert_issues, definitions=definitions)

	def test_pc_preset_json_syntax_error_reports_line(self) -> None:
		definitions = {"Definitions/Classic/PcPresets.json": '{"schemaVersion":1,\n"presets": [\n}'}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("invalid JSON", messages)

		self._with_temporary_game_data(self.PRESET_FILES, assert_issues, definitions=definitions)


if __name__ == "__main__":
	unittest.main()