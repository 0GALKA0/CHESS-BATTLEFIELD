using System;
using System.Collections.Generic;
using ChessBattlefield.Core;

namespace ChessBattlefield.AI
{
    /// <summary>Local alpha-beta opponent. Strength scales by search depth; no network or external engine required.</summary>
    public sealed class ChessAi
    {
        private static readonly int[] Values = { 0, 100, 320, 335, 500, 900, 20000 };
        private int nodes;
        private const int MaxNodes = 50000;
        private readonly Dictionary<string, TranspositionEntry> transpositions = new Dictionary<string, TranspositionEntry>();
        private struct TranspositionEntry
        {
            public int Depth, Score, Bound;
            public TranspositionEntry(int depth, int score, int bound) { Depth = depth; Score = score; Bound = bound; }
        }
        public int LastNodes { get; private set; }
        public ChessMove FindBestMove(ChessPosition position, int depth)
        {
            var moves=position.GetLegalMoves();if(moves.Count==0)return default;nodes=0;transpositions.Clear();ChessMove best=moves[0];int alpha=-32000,beta=32000;
            OrderMoves(position,moves);foreach(var move in moves){var child=position.Clone();child.ApplyUnchecked(move);int score=-Search(child,Math.Max(0,depth-1),-beta,-alpha,1);if(score>alpha){alpha=score;best=move;}}
            LastNodes=nodes;return best;
        }
        private int Search(ChessPosition p,int depth,int alpha,int beta,int ply)
        {
            if (++nodes > MaxNodes) return Evaluate(p) * (p.Turn == Side.White ? 1 : -1);
            var moves=p.GetLegalMoves();if(moves.Count==0)return p.IsInCheck(p.Turn)?-30000+ply:0;
            if(p.IsDrawBySeventyFiveMoveRule()||p.IsInsufficientMaterial())return 0;
            if(depth<=0)return Quiescence(p,alpha,beta,ply,4);
            int originalAlpha=alpha, originalBeta=beta; string key=p.ToFen();
            if(transpositions.TryGetValue(key,out var cached)&&cached.Depth>=depth)
            {
                if(cached.Bound==0)return cached.Score;
                if(cached.Bound==1)alpha=Math.Max(alpha,cached.Score);else beta=Math.Min(beta,cached.Score);
                if(alpha>=beta)return cached.Score;
            }
            OrderMoves(p,moves);int best=-32000;
            foreach(var m in moves){var child=p.Clone();child.ApplyUnchecked(m);int score=-Search(child,depth-1,-beta,-alpha,ply+1);if(score>best)best=score;if(score>alpha)alpha=score;if(alpha>=beta)break;}
            int bound=best<=originalAlpha?2:best>=originalBeta?1:0;
            transpositions[key]=new TranspositionEntry(depth,best,bound);
            return best;
        }
        private int Quiescence(ChessPosition p,int alpha,int beta,int ply,int remaining)
        {
            if (++nodes > MaxNodes) return Evaluate(p) * (p.Turn == Side.White ? 1 : -1);
            var moves=p.GetLegalMoves();bool check=p.IsInCheck(p.Turn);if(moves.Count==0)return check?-30000+ply:0;
            if(p.IsDrawBySeventyFiveMoveRule()||p.IsInsufficientMaterial())return 0;
            int stand=Evaluate(p)*(p.Turn==Side.White?1:-1);
            if(!check){if(stand>=beta)return beta;if(stand>alpha)alpha=stand;}
            if(remaining<=0)return stand;
            if(!check)moves.RemoveAll(m=>p[m.To]==0&&m.To!=p.EnPassantSquare&&m.Promotion==PieceKind.None);OrderMoves(p,moves);
            foreach(var m in moves){var child=p.Clone();child.ApplyUnchecked(m);int score=-Quiescence(child,-beta,-alpha,ply+1,remaining-1);if(score>=beta)return beta;if(score>alpha)alpha=score;}
            return alpha;
        }
        public static int EvaluateForWhite(ChessPosition p) => Evaluate(p);

        private static int Evaluate(ChessPosition p)
        {
            int score=0;for(int sq=0;sq<64;sq++){int piece=p[sq];if(piece==0)continue;int sign=Math.Sign(piece),kind=Math.Abs(piece),f=ChessMove.File(sq),r=ChessMove.Rank(sq),relativeRank=sign>0?r:7-r;int center=6-(Math.Abs(3-f)+Math.Abs(3-r));int positional=kind==1?relativeRank*7+center*2:kind==2||kind==3?center*8:kind==5?center*2:kind==6?-center*3:0;score+=sign*(Values[kind]+positional);}
            return score;
        }
        private static void OrderMoves(ChessPosition p,List<ChessMove> moves)
        {
            moves.Sort((a,b)=>MoveScore(p,b).CompareTo(MoveScore(p,a)));
        }
        private static int MoveScore(ChessPosition p,ChessMove m)
        {
            int target=Math.Abs(p[m.To]),attacker=Math.Abs(p[m.From]);int score=target==0?0:10000+Values[target]-Values[attacker]/10;if(m.Promotion!=PieceKind.None)score+=Values[(int)m.Promotion]+8000;if(Math.Abs(p[m.From])==1&&m.To==p.EnPassantSquare)score+=10000;return score;
        }
    }
}