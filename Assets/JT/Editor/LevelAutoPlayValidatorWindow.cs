using System;
using System.Collections.Generic;
using System.Text;
using JT.Domain;
using JT.Runtime.Flow;
using UnityEditor;
using UnityEngine;

namespace JT.Editor
{
    /// <summary>Editor-only batch autoplay/solvability check using each generated level's constructive witness.</summary>
    public sealed class LevelAutoPlayValidatorWindow : EditorWindow
    {
        private int _startLevel = 1;
        private int _levelCount = 100;
        private int _startingSeed = 11011;
        private int _boardWidth = 6;
        private int _boardHeight = 6;
        private int _minimumPieces = 4;
        private int _maximumPieces = 12;
        private int _minimumCellsPerPiece = 2;
        private int _maximumCellsPerPiece = 4;
        private int _generationAttempts = 40;
        private int _solverNodeBudget = 100000;
        private bool _includeGridForPassedLevels;

        [MenuItem("Window/JT/Level Auto Play Validator")]
        private static void Open() => GetWindow<LevelAutoPlayValidatorWindow>("Level Auto Play");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Procedural Level Auto Play", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Runs the normal 6x6 (4-12 pieces) and scheduled Hard 8x8 (6-12 pieces) generators across a level range, then auto-places every piece using the generator's witness. This is an Editor-only domain validation tool; it does not change the active game save or simulate drag/UI input.",
                MessageType.Info);
            _startLevel = Mathf.Max(1, EditorGUILayout.IntField("Start Level", _startLevel));
            _levelCount = Mathf.Clamp(EditorGUILayout.IntField("Levels To Test", _levelCount), 1, 10000);
            _startingSeed = EditorGUILayout.IntField("Starting Seed", _startingSeed);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Generation Settings", EditorStyles.boldLabel);
            _boardWidth = Mathf.Clamp(EditorGUILayout.IntField("Board Width", _boardWidth), 4, 64);
            _boardHeight = Mathf.Clamp(EditorGUILayout.IntField("Board Height", _boardHeight), 4, 64);
            _minimumPieces = Mathf.Clamp(EditorGUILayout.IntField("Minimum Pieces", _minimumPieces), 1, 64);
            _maximumPieces = Mathf.Clamp(EditorGUILayout.IntField("Maximum Pieces", _maximumPieces), _minimumPieces, 64);
            _minimumCellsPerPiece = Mathf.Clamp(EditorGUILayout.IntField("Minimum Cells / Piece", _minimumCellsPerPiece), 1, 64);
            _maximumCellsPerPiece = Mathf.Clamp(EditorGUILayout.IntField("Maximum Cells / Piece", _maximumCellsPerPiece), _minimumCellsPerPiece, 64);
            _boardWidth = Mathf.Max(_boardWidth, _maximumCellsPerPiece);
            _boardHeight = Mathf.Max(_boardHeight, _maximumCellsPerPiece);
            _generationAttempts = Mathf.Clamp(EditorGUILayout.IntField("Generation Attempts", _generationAttempts), 1, 10000);
            _solverNodeBudget = Mathf.Clamp(EditorGUILayout.IntField("Solver Node Budget", _solverNodeBudget), 1, 100000000);
            _includeGridForPassedLevels = EditorGUILayout.Toggle("Log Passed Grids", _includeGridForPassedLevels);
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("AUTO PLAY / VALIDATE LEVEL RANGE", GUILayout.Height(34)))
                    RunValidation();
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                EditorGUILayout.HelpBox("Stop Play Mode before running the batch validator.", MessageType.Warning);
        }

        private void RunValidation()
        {
            var settings = new PuzzleGenerationSettings(
                _minimumPieces, _maximumPieces, _minimumCellsPerPiece, _maximumCellsPerPiece,
                _boardWidth, _boardHeight, _generationAttempts, _solverNodeBudget);
            var normalGenerator = new PuzzleGenerator();
            var hardGenerator = new HardPuzzleGenerator();
            int seed = _startingSeed;
            int passed = 0;
            int failed = 0;
            var report = new StringBuilder();
            report.AppendLine($"[JT AUTO PLAY] Levels {_startLevel}-{(long)_startLevel + _levelCount - 1}; starting seed {_startingSeed}; settings {_boardWidth}x{_boardHeight}, pieces {_minimumPieces}-{_maximumPieces}, cells {_minimumCellsPerPiece}-{_maximumCellsPerPiece}.");

            for (int offset = 0; offset < _levelCount; offset++)
            {
                int levelNumber = _startLevel + offset;
                bool hard = PuzzleGameFlow.IsHardProgressionLevel(levelNumber);
                int levelSeed = hard ? GetHardLevelSeed(levelNumber) : seed;
                string title = hard ? $"HARD {levelNumber}" : $"NORMAL {levelNumber}";
                string failure = null;
                string grid = string.Empty;
                int pieceCount = 0;
                int targetCount = 0;
                int placementsApplied = 0;

                try
                {
                    if (hard)
                    {
                        HardGenerationResult generated = hardGenerator.Generate(levelSeed, settings);
                        if (!generated.Success)
                            failure = "Hard generator failed: " + generated.FailureReason;
                        else
                        {
                            pieceCount = generated.Level.Pieces.Count;
                            targetCount = generated.Level.BaseLevel.TargetCellCount;
                            var session = new HardModeSession(generated.Level);
                            grid = RenderHardGrid(generated.Level);
                            for (int i = 0; i < generated.Witness.Count; i++)
                            {
                                PiecePlacement placement = generated.Witness[i];
                                PlacementValidity validity = session.TryPlace(placement.PieceId, placement.Translation);
                                if (validity != PlacementValidity.Valid)
                                {
                                    failure = $"Witness placement {i + 1}/{generated.Witness.Count} failed for '{placement.PieceId}' at {placement.Translation}: {validity}.";
                                    break;
                                }
                                placementsApplied++;
                            }
                            if (failure == null && !session.IsComplete)
                                failure = BuildHardIncompleteReason(generated.Level, session);
                            if (failure == null && session.CollectedCoinCount != HardModeLevel.CoinCellCount)
                                failure = $"Witness completed hit requirements but collected {session.CollectedCoinCount}/{HardModeLevel.CoinCellCount} coin cells.";
                        }
                    }
                    else
                    {
                        GenerationResult generated = normalGenerator.Generate(levelSeed, settings);
                        if (!generated.Success)
                            failure = "Normal generator failed: " + generated.FailureReason;
                        else
                        {
                            pieceCount = generated.Level.Pieces.Count;
                            targetCount = generated.Level.TargetCellCount;
                            var session = new PuzzleSession(generated.Level);
                            grid = RenderNormalGrid(generated.Level);
                            for (int i = 0; i < generated.Witness.Count; i++)
                            {
                                PiecePlacement placement = generated.Witness[i];
                                PlacementValidity validity = session.TryPlace(placement.PieceId, placement.Translation);
                                if (validity != PlacementValidity.Valid)
                                {
                                    failure = $"Witness placement {i + 1}/{generated.Witness.Count} failed for '{placement.PieceId}' at {placement.Translation}: {validity}.";
                                    break;
                                }
                                placementsApplied++;
                            }
                            if (failure == null && !session.IsComplete)
                                failure = $"Witness placed {placementsApplied}/{generated.Witness.Count} pieces but covered {session.OccupiedCells.Count}/{generated.Level.TargetCellCount} target cells.";
                        }
                    }
                }
                catch (Exception exception)
                {
                    failure = "Exception during generation or autoplay: " + exception.GetType().Name + ": " + exception.Message;
                }

                if (failure == null)
                {
                    passed++;
                    report.AppendLine($"[PASS] {title} | seed={levelSeed} | target={targetCount} | pieces={pieceCount} | placements={placementsApplied}/{pieceCount}");
                    if (_includeGridForPassedLevels && !string.IsNullOrEmpty(grid)) report.AppendLine(grid);
                }
                else
                {
                    failed++;
                    report.AppendLine($"[FAIL] {title} | seed={levelSeed} | cause: {failure}");
                    report.AppendLine(string.IsNullOrEmpty(grid) ? "GRID: unavailable; generator did not return a candidate level." : grid);
                }

                // A scheduled Hard level replaces that normal milestone. The following normal
                // level continues from the deterministic Hard seed, matching the runtime seed chain.
                if (hard) seed = unchecked(levelSeed + 1);
                else seed = unchecked(seed + 1);
            }

            report.AppendLine($"[JT AUTO PLAY SUMMARY] passed={passed}, failed={failed}, total={_levelCount}.");
            string output = report.ToString();
            if (failed == 0) Debug.Log(output);
            else Debug.LogError(output);
            EditorUtility.DisplayDialog(
                "Level Auto Play Finished",
                $"Passed: {passed}\nFailed: {failed}\nTotal: {_levelCount}\n\nSee the Unity Console for each level's result, failure cause, and grid.",
                "OK");
        }

        private static int GetHardLevelSeed(int levelNumber) => unchecked((levelNumber * 7919) ^ 0x48415244);

        private static string BuildHardIncompleteReason(HardModeLevel level, HardModeSession session)
        {
            var missing = new List<string>();
            foreach (KeyValuePair<CellCoord, int> target in level.NumberedCells)
            {
                int actual = session.GetHitCount(target.Key);
                if (actual != target.Value) missing.Add($"{target.Key} needs {target.Value} hits but has {actual}");
            }
            CellCoord[] cells = level.CopyTargetCells();
            for (int i = 0; i < cells.Length; i++)
            {
                if (level.IsNumberedCell(cells[i])) continue;
                int actual = session.GetHitCount(cells[i]);
                if (actual != 1) missing.Add($"{cells[i]} needs 1 hit but has {actual}");
            }
            return "Hard witness did not complete the grid: " + string.Join("; ", missing.ToArray());
        }

        private static string RenderNormalGrid(PuzzleLevel level)
        {
            CellCoord[] cells = level.CopyTargetCells();
            return RenderGrid(cells, null);
        }

        private static string RenderHardGrid(HardModeLevel level)
        {
            var labels = new Dictionary<CellCoord, char>();
            foreach (KeyValuePair<CellCoord, int> cell in level.NumberedCells)
                labels[cell.Key] = cell.Value.ToString()[0];
            foreach (CellCoord cell in level.CoinCells) labels[cell] = '$';
            return RenderGrid(level.CopyTargetCells(), labels);
        }

        private static string RenderGrid(CellCoord[] cells, IDictionary<CellCoord, char> labels)
        {
            if (cells == null || cells.Length == 0) return "GRID: empty";
            int minX = cells[0].X, maxX = cells[0].X, minY = cells[0].Y, maxY = cells[0].Y;
            for (int i = 1; i < cells.Length; i++)
            {
                minX = Math.Min(minX, cells[i].X); maxX = Math.Max(maxX, cells[i].X);
                minY = Math.Min(minY, cells[i].Y); maxY = Math.Max(maxY, cells[i].Y);
            }
            var target = new HashSet<CellCoord>(cells);
            var grid = new StringBuilder("GRID (y increases downward; # = target, . = empty; Hard: 1/2/3 = required hits, $ = coin)\n");
            for (int y = maxY; y >= minY; y--)
            {
                grid.Append(y.ToString().PadLeft(3)).Append(" | ");
                for (int x = minX; x <= maxX; x++)
                {
                    var cell = new CellCoord(x, y);
                    if (!target.Contains(cell)) grid.Append(". ");
                    else if (labels != null && labels.TryGetValue(cell, out char label)) grid.Append(label).Append(' ');
                    else grid.Append("# ");
                }
                grid.AppendLine();
            }
            grid.Append("     +-");
            for (int x = minX; x <= maxX; x++) grid.Append("--");
            grid.AppendLine();
            grid.Append("       ");
            for (int x = minX; x <= maxX; x++) grid.Append(x.ToString().PadLeft(2));
            return grid.ToString();
        }
    }
}
