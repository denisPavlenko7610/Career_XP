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

	@staticmethod
	def _housing_test_csv(offer_count: int = 10, include_free: bool = True) -> str:
		rows = [
			"classic.housing.01,classic.housing.01.name,free,0,0,10,0,0",
			"classic.housing.02,classic.housing.02.name,rental,0,10000,20,0,0",
			"classic.housing.03,classic.housing.03.name,rental,0,25000,30,0,0",
			"classic.housing.04,classic.housing.04.name,rental,0,45000,40,0,0",
			"classic.housing.05,classic.housing.05.name,rental,0,85000,50,0,0",
			"classic.housing.06,classic.housing.06.name,purchase,3500000,0,60,4000,17500",
			"classic.housing.07,classic.housing.07.name,purchase,7500000,0,70,4000,37500",
			"classic.housing.08,classic.housing.08.name,purchase,15000000,0,80,4000,75000",
			"classic.housing.09,classic.housing.09.name,purchase,40000000,0,90,4000,200000",
			"classic.housing.10,classic.housing.10.name,purchase,100000000,0,100,4000,500000",
		]

		if not include_free:
			rows[0] = "classic.housing.01,classic.housing.01.name,rental,0,100,10,0,0"

		return "id,nameKey,ownershipType,purchaseMinor,rentMinorMonthly,comfort,resaleBps,maintenanceMinorMonthly\n" + "\n".join(rows[:offer_count]) + "\n"

	@staticmethod
	def _transport_test_csv(vehicle_count: int = 10) -> str:
		rows = [
			f"classic.transport.{index:02},classic.transport.{index:02}.name,{index * 100},{400 * index},4000,1"
			for index in range(1, vehicle_count + 1)
		]

		return "id,nameKey,priceMinor,travelTimeReductionBps,resaleBps,maintenanceMinorMonthly\n" + "\n".join(rows) + "\n"

	@staticmethod
	def _business_test_csv(business_count: int = 9) -> str:
		setup_costs = (100000, 300000, 800000, 1500000, 3000000, 6000000, 12000000, 25000000, 50000000)
		rows = []

		for index, setup_cost_minor in enumerate(setup_costs[:business_count], start=1):
			gross_per_minute_minor = setup_cost_minor * 8 // 100
			upkeep_per_minute_minor = setup_cost_minor * 3 // 100
			rows.append(
				f"classic.business.{index:02},classic.business.{index:02}.name,{setup_cost_minor},{gross_per_minute_minor},{upkeep_per_minute_minor},classic.rank.02,5,{setup_cost_minor // 10},1000,700"
			)

		return "id,nameKey,setupCostMinor,grossPerMinuteMinor,upkeepPerMinuteMinor,requiredRankId,maxLevel,upgradeBaseCostMinor,incomeGrowthBpsPerLevel,maxNetReturnBps\n" + "\n".join(rows) + "\n"

	@staticmethod
	def _business_test_ranks() -> str:
		return "id,requiredCourseId\n" + "\n".join(f"classic.rank.{rank:02}," for rank in range(2, 11)) + "\n"

	@staticmethod
	def _business_test_localization() -> str:
		rows = [f"classic.business.{index:02}.name,Test business,Test business,Test business" for index in range(1, 10)]

		return "key,en,uk,ru\n" + "\n".join(rows) + "\n"

	def test_project_game_data_passes_validation(self) -> None:
		game_data = PROJECT_ROOT / "Assets" / "_Project" / "Content" / "GameData"
		issues = validate_game_data(game_data)

		self.assertEqual([], [str(issue) for issue in issues])

	def test_housing_catalog_rejects_invalid_types_costs_and_comfort(self) -> None:
		housing = self._housing_test_csv()
		housing = housing.replace("classic.housing.02,classic.housing.02.name,rental,0,10000,20,0,0", "classic.housing.02,classic.housing.02.name,lease,0,10000,20,0,0")
		housing = housing.replace("classic.housing.03,classic.housing.03.name,rental,0,25000,30,0,0", "classic.housing.03,classic.housing.03.name,rental,1,25000,30,0,0")
		housing = housing.replace("classic.housing.06,classic.housing.06.name,purchase,3500000,0,60,4000,17500", "classic.housing.06,classic.housing.06.name,purchase,3500000,1,101,10000,0")
		files = {"Catalogs/Classic/Housing.csv": housing}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.housing.02.ownershipType", messages)
			self.assertIn("classic.housing.03.purchaseMinor", messages)
			self.assertIn("classic.housing.06.rentMinorMonthly", messages)
			self.assertIn("classic.housing.06.comfort", messages)
			self.assertIn("classic.housing.06.resaleBps", messages)
			self.assertIn("classic.housing.06.maintenanceMinorMonthly", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_housing_catalog_requires_ten_offers_and_one_free_option(self) -> None:
		files = {"Catalogs/Classic/Housing.csv": self._housing_test_csv(offer_count=9, include_free=False)}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("must define exactly 10 offers", messages)
			self.assertIn("must include exactly one free option", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_transport_catalog_rejects_wrong_count_and_invalid_values(self) -> None:
		transports = self._transport_test_csv(vehicle_count=9)
		transports = transports.replace("classic.transport.01,classic.transport.01.name,100,400,4000,1", "classic.transport.01,classic.transport.01.name,0,10001,10000,0")
		files = {"Catalogs/Classic/Transport.csv": transports}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("must define exactly 10 vehicles", messages)
			self.assertIn("classic.transport.01.priceMinor: must be positive", messages)
			self.assertIn("classic.transport.01.travelTimeReductionBps", messages)
			self.assertIn("classic.transport.01.resaleBps", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_business_catalog_requires_nine_entries_and_price_boundaries(self) -> None:
		businesses = self._business_test_csv(business_count=8).replace(
			"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.02,5,10000,1000,700",
			"classic.business.01,classic.business.01.name,99999,8000,3000,classic.rank.02,5,10000,1000,700",
		)
		files = {
			"Catalogs/Classic/Businesses.csv": businesses,
			"Catalogs/Classic/CareerRanks.csv": self._business_test_ranks(),
			"Localization/Strings.csv": self._business_test_localization(),
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("must define exactly 9 businesses", messages)
			self.assertIn("classic.business.01.setupCostMinor", messages)
			self.assertIn("must span setup costs from 1000 to 500000 dollars", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_business_catalog_rejects_invalid_monthly_return_and_level(self) -> None:
		businesses = self._business_test_csv().replace(
			"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.02,5,10000,1000,700",
			"classic.business.01,classic.business.01.name,100000,3100,3000,classic.rank.02,4,10000,1000,700",
		)
		files = {
			"Catalogs/Classic/Businesses.csv": businesses,
			"Catalogs/Classic/CareerRanks.csv": self._business_test_ranks(),
			"Localization/Strings.csv": self._business_test_localization(),
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.business.01.upkeepPerMinuteMinor", messages)
			self.assertIn("net return per minute must be between 3% and 7% of setup cost", messages)
			self.assertIn("classic.business.01.maxLevel: must be 5", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_business_catalog_rejects_invalid_upgrade_values(self) -> None:
		businesses = self._business_test_csv().replace(
			"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.02,5,10000,1000,700",
			"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.02,5,9999,0,701",
		)
		files = {
			"Catalogs/Classic/Businesses.csv": businesses,
			"Catalogs/Classic/CareerRanks.csv": self._business_test_ranks(),
			"Localization/Strings.csv": self._business_test_localization(),
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.business.01.upgradeBaseCostMinor: must equal 10% of setupCostMinor", messages)
			self.assertIn("classic.business.01.incomeGrowthBpsPerLevel: must be between 1 and 10000", messages)
			self.assertIn("classic.business.01.maxNetReturnBps: must be between 300 and 700", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_travel_flag_is_required_for_actions_and_gigs(self) -> None:
		files = {
			"Catalogs/Classic/Actions.csv": "id,nameKey\nclassic.action.remote,classic.action.remote.name\n",
			"Catalogs/Classic/Gigs.csv": "id,nameKey,requiresTravel\nclassic.gig.remote,classic.gig.remote.name,yes\n",
		}

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("Catalogs/Classic/Actions.csv:1: <schema>.requiresTravel: required column is missing", messages)
			self.assertIn("classic.gig.remote.requiresTravel: must be true or false", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_project_quiz_answers_map_to_one_correct_option(self) -> None:
		game_data = PROJECT_ROOT / "Assets" / "_Project" / "Content" / "GameData"
		quiz_path = game_data / "Catalogs" / "Classic" / "QuizQuestions.csv"

		with quiz_path.open("r", encoding="utf-8", newline="") as source:
			questions = list(csv.DictReader(source))

		difficulty_counts = {1: 0, 2: 0, 3: 0}
		correct_indices = set()

		for question in questions:
			difficulty_counts[int(question["difficulty"])] += 1
			correct_index = int(question["correctIndex"])
			correct_indices.add(correct_index)
			option_keys = [question["optionAKey"], question["optionBKey"], question["optionCKey"]]

			self.assertEqual(question["id"] + ".a", option_keys[correct_index])

		self.assertEqual(30, len(questions))
		self.assertEqual({1: 10, 2: 10, 3: 10}, difficulty_counts)
		self.assertEqual({0, 1, 2}, correct_indices)

	def _quiz_test_files(
		self,
		question_count: int = 30,
		correct_index_override: int | None = None,
		missing_translation: tuple[str, str] | None = None,
		duplicate_options: bool = False,
		include_explanation_key: bool = True,
	) -> dict[str, str]:
		questions = io.StringIO(newline="")
		question_writer = csv.writer(questions, lineterminator="\n")
		question_headers = (
			"id",
			"difficulty",
			"questionKey",
			"optionAKey",
			"optionBKey",
			"optionCKey",
			"correctIndex",
			"explanationKey",
		)

		if not include_explanation_key:
			question_headers = question_headers[:-1]

		question_writer.writerow(question_headers)
		localization = io.StringIO(newline="")
		localization_writer = csv.writer(localization, lineterminator="\n")
		localization_writer.writerow(("key", "en", "uk", "ru"))

		for number in range(1, question_count + 1):
			question_id = f"classic.quiz.{number:02d}"
			difficulty = (number - 1) // 10 + 1
			correct_index = (number - 1) % 3

			if number == 1 and correct_index_override is not None:
				correct_index = correct_index_override

			option_keys = ["a", "b", "c"]

			if correct_index == 1:
				option_keys = ["b", "a", "c"]
			elif correct_index == 2:
				option_keys = ["b", "c", "a"]

			question_row = [
				question_id,
				str(difficulty),
				question_id + ".question",
				question_id + "." + option_keys[0],
				question_id + "." + option_keys[1],
				question_id + "." + option_keys[2],
				str(correct_index),
			]

			if include_explanation_key:
				question_row.append(question_id + ".explanation")

			question_writer.writerow(question_row)
			localized_values = {
				"question": (f"Question {number:02d}?", f"Питання {number:02d}?", f"Вопрос {number:02d}?"),
				"a": (f"Answer A {number:02d}", f"Відповідь A {number:02d}", f"Ответ A {number:02d}"),
				"b": (f"Answer B {number:02d}", f"Відповідь B {number:02d}", f"Ответ B {number:02d}"),
				"c": (f"Answer C {number:02d}", f"Відповідь C {number:02d}", f"Ответ C {number:02d}"),
				"explanation": (
					"The marked option is correct in this sample question.",
					"Позначений варіант правильний у цьому тестовому запитанні.",
					"Отмеченный вариант верен в этом тестовом вопросе.",
				),
			}

			for suffix, values in localized_values.items():
				if suffix == "explanation" and not include_explanation_key:
					continue

				if duplicate_options and number == 1 and suffix == "b":
					values = localized_values["a"]

				localized_key = question_id + "." + suffix
				localized_row = [localized_key, *values]

				if missing_translation is not None and missing_translation[0] == localized_key:
					locale_index = ("en", "uk", "ru").index(missing_translation[1]) + 1
					localized_row[locale_index] = ""

				localization_writer.writerow(localized_row)

		return {
			"Catalogs/Classic/QuizQuestions.csv": questions.getvalue(),
			"Localization/Strings.csv": localization.getvalue(),
		}

	def test_quiz_bank_accepts_minimum_coverage_and_answer_index_boundaries(self) -> None:
		self._with_temporary_game_data(self._quiz_test_files(), lambda issues: self.assertEqual([], issues))

	def test_quiz_bank_rejects_out_of_range_correct_index_and_missing_translation(self) -> None:
		files = self._quiz_test_files(
			correct_index_override=3,
			missing_translation=("classic.quiz.01.explanation", "uk"),
		)

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("classic.quiz.01.correctIndex", messages)
			self.assertIn("classic.quiz.01.explanationKey", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_quiz_bank_requires_thirty_questions_and_ten_per_difficulty(self) -> None:
		files = self._quiz_test_files(question_count=29)

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("at least 30 question(s)", messages)
			self.assertIn("difficulty 3 must have at least 10 question(s)", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_quiz_bank_rejects_duplicate_answer_options(self) -> None:
		files = self._quiz_test_files(duplicate_options=True)

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("duplicate answer option text", messages)

		self._with_temporary_game_data(files, assert_issues)

	def test_quiz_bank_requires_explanation_key(self) -> None:
		files = self._quiz_test_files(include_explanation_key=False)

		def assert_issues(issues) -> None:
			messages = "\n".join(str(issue) for issue in issues)
			self.assertIn("required column is missing", messages)

		self._with_temporary_game_data(files, assert_issues)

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
				"Catalogs/Classic/Actions.csv": "id,costMinor,requiresTravel\nclassic.action.study,100,false\n",
			})
			self._write_game_data(current, {
				"ContentVersion.csv": "contentVersion\n2\n",
				"Catalogs/Classic/Actions.csv": "id,costMinor,requiresTravel\nclassic.action.study,200,false\n",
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
			"Catalogs/Classic/Actions.csv": "id,nameKey,durationMinutes,costMinor,minimumEnergy,minimumSatiety,maximumSatiety,rewardXp,energyDelta,satietyDelta,cooldownMinutes,handlerId,targetPcRating,requiresTravel\n"
			"classic.action.boundary,classic.action.boundary.name,0,0,0,100,100,0,-5,0,0,always,120,false\n",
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
			"Catalogs/Classic/Businesses.csv": self._business_test_csv(),
			"Catalogs/Classic/Equipment.csv": "id,prerequisiteEquipmentId\n"
			"classic.pc.cpu.1,\n"
			"classic.pc.cpu.2,classic.pc.cpu.1\n",
			"Localization/Strings.csv": self._business_test_localization(),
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
			"Catalogs/Classic/Businesses.csv": self._business_test_csv(),
			"Catalogs/Classic/Equipment.csv": "id,prerequisiteEquipmentId\n"
			"classic.pc.cpu.1,classic.pc.cpu.2\n"
			"classic.pc.cpu.2,classic.pc.cpu.1\n"
			"classic.pc.cpu.3,classic.pc.cpu.1\n",
			"Localization/Strings.csv": self._business_test_localization(),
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