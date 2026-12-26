using System;
using System.Collections.Generic;

namespace ChessBattlefield.Core
{
    public sealed class ChessMoveAnalysis
    {
        public int Ply { get; internal set; }
        public string Side { get; internal set; }
        public string PlayedMove { get; internal set; }
        public string BestMove { get; internal set; }
        public int CentipawnLoss { get; internal set; }
        public string Classification { get; internal set; }
    }

    public sealed class ChessGameAnalysis
    {
        public List<ChessMoveAnalysis> Moves { get; } = new List<ChessMoveAnalysis>();
        public float Accuracy { get; internal set; }
        public int Blunders { get; internal set; }
        public int Mistakes { get; internal set; }
        public int Inaccuracies { get; internal set; }
    }

    /// <summary>
    /// Lightweight local post-game review. Reconstructs each played move from consecutive FEN
    /// snapshots, compares it with a shallow engine choice, and reports centipawn-loss bands.
    /// This is an offline coaching estimate, not a Stockfish/cloud evaluation.
    /// </summary>
    public static class ChessGameAnalyzer
    {
        public static ChessGameAnalysis Analyze(IList<string> positionHistory, IList<string> labelledMoves, int depth = 2)
        {
            if (positionHistory == null) throw new ArgumentNullException(nameof(positionHistory));
            if (labelledMoves == null) throw new ArgumentNullException(nameof(labelledMoves));
            if (positionHistory.Count < 2) throw new ArgumentException("At least one completed move is required.", nameof(positionHistory));
            if (positionHistory.Count != labelledMoves.Count + 1)
                throw new ArgumentException("Position history must contain exactly one more entry than the move log.", nameof(positionHistory));

            depth = Math.Max(1, Math.Min(3, depth));
            var report = new ChessGameAnalysis();
            var engine = new ChessBattlefield.AI.ChessAi();
            long totalLoss = 0;

            for (int i = 0; i < labelledMoves.Count; i++)
            {
                var before = new ChessPosition();
                var after = new ChessPosition();
                before.LoadFen(positionHistory[i]);
                after.LoadFen(positionHistory[i + 1]);
                Side mover = before.Turn;
                ChessMove played = default;
                bool found = false;
                foreach (var candidate in before.GetLegalMoves())
                {
                    var child = before.Clone();
                    child.ApplyUnchecked(candidate);
                    if (child.ToFen() == after.ToFen())
                    {
                        played = candidate;
                        found = true;
                        break;
                    }
                }
                if (!found) throw new InvalidOperationException("Could not reconstruct move at ply " + (i + 1) + ".");

                ChessMove best = engine.FindBestMove(before, depth);
                var bestPosition = before.Clone();
                bestPosition.ApplyUnchecked(best);
                int bestScore = ScoreForMover(bestPosition, mover);
                int playedScore = ScoreForMover(after, mover);
                int loss = Math.Max(0, bestScore - playedScore);

                var item = new ChessMoveAnalysis
                {
                    Ply = i + 1,
                    Side = mover == Side.White ? "Белые" : "Чёрные",
                    PlayedMove = played.ToString(),
                    BestMove = best.ToString(),
                    CentipawnLoss = loss,
                    Classification = Classify(loss)
                };
                report.Moves.Add(item);
                totalLoss += loss;
                if (loss >= 250) report.Blunders++;
                else if (loss >= 120) report.Mistakes++;
                else if (loss >= 50) report.Inaccuracies++;
            }

            double averageLoss = report.Moves.Count == 0 ? 0 : (double)totalLoss / report.Moves.Count;
            report.Accuracy = (float)Math.Max(0, Math.Min(100, 100.0 * Math.Exp(-averageLoss / 350.0)));
            return report;
        }

        private static int ScoreForMover(ChessPosition position, Side mover)
        {
            if (position.IsCheckmate()) return 30000;
            if (position.IsStalemate() || position.IsDrawBySeventyFiveMoveRule() || position.IsInsufficientMaterial()) return 0;
            int whiteScore = ChessBattlefield.AI.ChessAi.EvaluateForWhite(position);
            return mover == Side.White ? whiteScore : -whiteScore;
        }

        private static string Classify(int loss)
        {
            if (loss < 50) return "Хороший ход";
            if (loss < 120) return "Неточность";
            if (loss < 250) return "Ошибка";
            return "Зевок";
        }
    }
}