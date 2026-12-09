import unittest
from dataclasses import dataclass

from main import clean_display_name, qualifies_for_top_five, validate_game_id


@dataclass
class FakeScoreDocument:
    id: str
    score: int

    def get(self, field):
        return getattr(self, field)


class LeaderboardLogicTests(unittest.TestCase):
    def test_empty_board_accepts_score(self):
        self.assertTrue(qualifies_for_top_five(1, "player", []))

    def test_board_with_room_accepts_score(self):
        board = [FakeScoreDocument("one", 10), FakeScoreDocument("two", 5)]
        self.assertTrue(qualifies_for_top_five(1, "player", board))

    def test_score_above_cutoff_qualifies(self):
        board = [FakeScoreDocument(str(index), 100 - index) for index in range(5)]
        self.assertTrue(qualifies_for_top_five(96, "player", board))

    def test_tie_at_cutoff_does_not_displace_existing_player(self):
        board = [FakeScoreDocument(str(index), 100 - index) for index in range(5)]
        self.assertFalse(qualifies_for_top_five(96, "player", board))

    def test_existing_top_five_player_keeps_place(self):
        board = [FakeScoreDocument("player", 10)] + [
            FakeScoreDocument(str(index), 100 - index) for index in range(4)
        ]
        self.assertTrue(qualifies_for_top_five(10, "player", board))

    def test_display_name_is_trimmed_and_validated(self):
        self.assertEqual(clean_display_name("  Sky Runner  "), "Sky Runner")
        with self.assertRaises(Exception):
            clean_display_name("<b>Player</b>")

    def test_game_id_is_validated(self):
        self.assertEqual(validate_game_id("coin-collector-adventure"), "coin-collector-adventure")
        with self.assertRaises(Exception):
            validate_game_id("../private")


if __name__ == "__main__":
    unittest.main()
