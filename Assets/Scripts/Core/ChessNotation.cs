using System;
using System.Text;

namespace ChessBattlefield.Core
{
    /// <summary>Formats legal moves in standard algebraic notation (SAN).</summary>
    public static class ChessNotation
    {
        public static string ToSan(ChessPosition position, ChessMove move)
        {
            if (!position.GetLegalMoves().Contains(move)) throw new ArgumentException("Move is not legal in this position.", nameof(move));
            int piece = position[move.From];
            int kind = Math.Abs(piece);
            bool capture = position[move.To] != 0 || (kind == (int)PieceKind.Pawn && move.To == position.EnPassantSquare);
            var san = new StringBuilder();

            if (kind == (int)PieceKind.King && Math.Abs(move.To - move.From) == 2)
            {
                san.Append(move.To > move.From ? "O-O" : "O-O-O");
            }
            else
            {
                if (kind != (int)PieceKind.Pawn)
                {
                    san.Append(PieceLetter(kind));
                    bool sameFile = false, sameRank = false, ambiguous = false;
                    foreach (var other in position.GetLegalMoves())
                    {
                        if (other.From == move.From || other.To != move.To) continue;
                        if (Math.Abs(position[other.From]) != kind) continue;
                        ambiguous = true;
                        if (ChessMove.File(other.From) == ChessMove.File(move.From)) sameFile = true;
                        if (ChessMove.Rank(other.From) == ChessMove.Rank(move.From)) sameRank = true;
                    }
                    if (ambiguous)
                    {
                        if (!sameFile) san.Append((char)('a' + ChessMove.File(move.From)));
                        else if (!sameRank) san.Append((char)('1' + ChessMove.Rank(move.From)));
                        else
                        {
                            san.Append((char)('a' + ChessMove.File(move.From)));
                            san.Append((char)('1' + ChessMove.Rank(move.From)));
                        }
                    }
                }
                else if (capture) san.Append((char)('a' + ChessMove.File(move.From)));

                if (capture) san.Append('x');
                san.Append((char)('a' + ChessMove.File(move.To)));
                san.Append((char)('1' + ChessMove.Rank(move.To)));
                if (move.Promotion != PieceKind.None) san.Append('=').Append(PieceLetter((int)move.Promotion));
            }

            var next = position.Clone();
            next.ApplyUnchecked(move);
            if (next.IsCheckmate()) san.Append('#');
            else if (next.IsInCheck(next.Turn)) san.Append('+');
            return san.ToString();
        }

        private static char PieceLetter(int kind)
        {
            switch (kind)
            {
                case (int)PieceKind.King: return 'K';
                case (int)PieceKind.Queen: return 'Q';
                case (int)PieceKind.Rook: return 'R';
                case (int)PieceKind.Bishop: return 'B';
                case (int)PieceKind.Knight: return 'N';
                default: return '?';
            }
        }
    }
}
