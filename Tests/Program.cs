using ChessBattlefield.Core;
using ChessBattlefield.AI;

static class Tests
{
    static int checks;
    static void Assert(bool value,string name){checks++;if(!value)throw new Exception("FAILED: "+name);Console.WriteLine("PASS "+name);}
    static long Perft(ChessPosition p,int depth){if(depth==0)return 1;long n=0;foreach(var m in p.GetLegalMoves()){var c=p.Clone();c.ApplyUnchecked(m);n+=Perft(c,depth-1);}return n;}
    static void Main()
    {
        var start=new ChessPosition();Assert(Perft(start,1)==20,"initial position perft depth 1 = 20");Assert(Perft(start,2)==400,"initial position perft depth 2 = 400");Assert(Perft(start,3)==8902,"initial position perft depth 3 = 8902");Assert(Perft(start,4)==197281,"initial position perft depth 4 = 197281");
        var p=new ChessPosition();p.LoadFen("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");Assert(Perft(p,1)==48,"Kiwipete perft depth 1 = 48");Assert(Perft(p,2)==2039,"Kiwipete perft depth 2 = 2039");Assert(Perft(p,3)==97862,"Kiwipete perft depth 3 = 97862");p.SetInitial();foreach(var uci in new[]{"e2e4","e7e5","g1f3","b8c6","f1b5"}){var m=p.GetLegalMoves().Find(x=>x.ToString()==uci);Assert(p.TryMakeMove(m),"legal opening move "+uci);}Assert(p.Turn==Side.Black,"side to move changes");
        p.LoadFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");var castle=p.GetLegalMoves();Assert(castle.Exists(m=>m.ToString()=="e1g1")&&castle.Exists(m=>m.ToString()=="e1c1"),"both white castling moves available");Assert(p.TryMakeMove(castle.Find(m=>m.ToString()=="e1g1")),"kingside castling executes");Assert(p[5,0]==4&&p[6,0]==6,"castling moves rook and king");
        p.LoadFen("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");Assert(p.GetLegalMoves().Exists(m=>m.ToString()=="e5d6"),"en passant capture available");Assert(p.RepetitionKey().EndsWith(" d6"),"legal en-passant target retained in repetition key");Assert(p.TryMakeMove(p.GetLegalMoves().Find(m=>m.ToString()=="e5d6")),"en passant executes");Assert(p[3,4]==0&&p[3,5]==1,"en passant removes captured pawn");
        p.LoadFen("7k/P7/8/8/8/8/8/7K w - - 0 1");var promos=p.GetLegalMoves();Assert(promos.Exists(m=>m.ToString()=="a7a8q")&&promos.Exists(m=>m.ToString()=="a7a8n"),"promotion choices generated");Assert(p.TryMakeMove(promos.Find(m=>m.ToString()=="a7a8n"))&&p[0,7]==2,"knight promotion executes");
        p.LoadFen("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");Assert(p.IsCheckmate(),"checkmate detected");p.LoadFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");Assert(p.IsStalemate(),"stalemate detected");
        p.LoadFen("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1");Assert(Perft(p,1)==14,"endgame perft depth 1 = 14");Assert(Perft(p,2)==191,"endgame perft depth 2 = 191");
        p.LoadFen("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1");Assert(Perft(p,1)==6,"promotion test position perft depth 1 = 6");Assert(Perft(p,2)==264,"promotion test position perft depth 2 = 264");
        p.LoadFen("4r1k1/8/8/8/8/8/4R3/4K3 w - - 0 1");Assert(p.GetLegalMovesFrom(ChessMove.ParseSquare("e2")).TrueForAll(m=>ChessMove.File(m.To)==4),"pinned rook cannot expose its king");
        p.LoadFen("k3r3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");Assert(!p.GetLegalMoves().Exists(m=>m.ToString()=="e5d6"),"en-passant cannot expose the king");Assert(p.RepetitionKey().EndsWith(" -"),"pinned en-passant target omitted from repetition key");
        p.LoadFen("r3k2r/8/8/8/8/5r2/8/R3K2R w KQkq - 0 1");Assert(!p.GetLegalMoves().Exists(m=>m.ToString()=="e1g1"),"castling through an attacked square is illegal");
        p.LoadFen("4k3/8/8/8/8/8/8/4K3 w - e6 0 1");Assert(p.RepetitionKey().EndsWith(" -"),"irrelevant en-passant target omitted from repetition key");p.LoadFen("4k3/8/8/8/8/8/8/4K3 w - - 150 1");Assert(p.IsDrawBySeventyFiveMoveRule(),"seventy-five-move automatic draw threshold");p.SetInitial();var sanMove=p.GetLegalMoves().Find(m=>m.ToString()=="e2e4");Assert(ChessNotation.ToSan(p,sanMove)=="e4","SAN pawn advance");p.LoadFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");sanMove=p.GetLegalMoves().Find(m=>m.ToString()=="e1g1");Assert(ChessNotation.ToSan(p,sanMove)=="O-O","SAN kingside castling");p.LoadFen("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1");sanMove=p.GetLegalMoves().Find(m=>m.ToString()=="e4d5");Assert(ChessNotation.ToSan(p,sanMove)=="exd5","SAN pawn capture");p.LoadFen("7k/P7/8/8/8/8/8/7K w - - 0 1");sanMove=p.GetLegalMoves().Find(m=>m.ToString()=="a7a8q");Assert(ChessNotation.ToSan(p,sanMove)=="a8=Q+","SAN promotion with check");p.LoadFen("7k/8/5KQ1/8/8/8/8/8 w - - 0 1");sanMove=p.GetLegalMoves().Find(m=>m.ToString()=="g6g7");Assert(ChessNotation.ToSan(p,sanMove)=="Qg7#","SAN checkmate suffix");p.LoadFen("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1");sanMove=p.GetLegalMoves().Find(m=>m.ToString()=="b1d2");Assert(ChessNotation.ToSan(p,sanMove)=="Nbd2","SAN file disambiguation");p.SetInitial();Assert(p.ToFen()=="rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1","FEN round-trip");Assert(p.RepetitionKey()=="rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -","FEN repetition key");var ai=new ChessAi();var best=ai.FindBestMove(p,2);Assert(p.GetLegalMoves().Contains(best),"AI returns a legal move");Assert(ai.LastNodes>0,"AI searches nodes");p.LoadFen("7k/8/5KQ1/8/8/8/8/8 w - - 0 1");best=ai.FindBestMove(p,2);Assert(best.ToString()=="g6g7","AI finds mate in one");
        string pgn=ChessPgn.Format(new List<string>{"Белые: e4","Чёрные: e5","Белые: Nf3"},"*");Assert(pgn.Contains("1. e4 e5 2. Nf3 *"),"PGN exports paired SAN moves and result");string finishedPgn=ChessPgn.Format(new List<string>{"Белые: Qg7#"},"1-0");Assert(finishedPgn.Contains("[Result \"1-0\"]"),"PGN result header preserved");Assert(finishedPgn.EndsWith("1. Qg7# 1-0"),"PGN supports a game ending after White move");
        var analysisPositions = new List<string>();
        var analysisMoves = new List<string>();
        var ap = new ChessPosition(); analysisPositions.Add(ap.ToFen());
        foreach (var uci in new[]{"e2e4","e7e5","g1f3","b8c6"}) {
            var am = ap.GetLegalMoves().Find(x=>x.ToString()==uci);
            analysisMoves.Add((ap.Turn==Side.White?"Белые: ":"Чёрные: ")+ChessNotation.ToSan(ap,am));
            ap.TryMakeMove(am); analysisPositions.Add(ap.ToFen());
        }
        var report = ChessGameAnalyzer.Analyze(analysisPositions, analysisMoves, 1);
        Assert(report.Moves.Count==4,"post-game analysis covers every played ply");
        Assert(report.Moves[0].PlayedMove=="e2e4","post-game analysis reconstructs played UCI move");
        Assert(report.Accuracy>=0&&report.Accuracy<=100,"post-game accuracy is bounded 0..100");
        Assert(report.Moves.TrueForAll(x=>x.Classification!=null),"every analyzed move receives a classification");
        Console.WriteLine($"ALL TESTS PASSED: {checks}");
    }
}