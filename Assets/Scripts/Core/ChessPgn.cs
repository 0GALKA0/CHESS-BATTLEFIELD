using System;
using System.Collections.Generic;
using System.Text;

namespace ChessBattlefield.Core
{
    /// <summary>Exports the game's SAN move log as a portable PGN record.</summary>
    public static class ChessPgn
    {
        public static string Format(IList<string> labelledMoves, string result)
        {
            if (labelledMoves == null) throw new ArgumentNullException(nameof(labelledMoves));
            if (result != "1-0" && result != "0-1" && result != "1/2-1/2" && result != "*")
                throw new ArgumentException("Invalid PGN result.", nameof(result));

            var pgn = new StringBuilder();
            pgn.AppendLine("[Event \"CHESS: BATTLEFIELD\"]");
            pgn.AppendLine("[Site \"Local\"]");
            pgn.AppendLine("[Date \"????.??.??\"]");
            pgn.AppendLine("[Round \"-\"]");
            pgn.AppendLine("[White \"White\"]");
            pgn.AppendLine("[Black \"Black\"]");
            pgn.AppendLine("[Result \"" + result + "\"]");
            pgn.AppendLine();

            int moveNumber = 1;
            string whiteMove = null;
            foreach (string entry in labelledMoves)
            {
                if (entry == null) continue;
                if (entry.StartsWith("Белые: ", StringComparison.Ordinal))
                {
                    if (whiteMove != null) pgn.Append(moveNumber++).Append(". ").Append(whiteMove).Append(' ');
                    whiteMove = entry.Substring("Белые: ".Length);
                }
                else if (entry.StartsWith("Чёрные: ", StringComparison.Ordinal))
                {
                    if (whiteMove == null) pgn.Append(moveNumber).Append(". ");
                    else pgn.Append(moveNumber).Append(". ").Append(whiteMove).Append(' ');
                    pgn.Append(entry.Substring("Чёрные: ".Length)).Append(' ');
                    moveNumber++;
                    whiteMove = null;
                }
            }
            if (whiteMove != null) pgn.Append(moveNumber).Append(". ").Append(whiteMove).Append(' ');
            pgn.Append(result);
            return pgn.ToString();
        }
    }
}
