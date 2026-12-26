using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using ChessBattlefield.Core;
using ChessBattlefield.AI;
using UnityEngine;

/// <summary>Runtime 3D chess table. The rules are handled only by ChessPosition.</summary>
public sealed class ChessBattlefieldGame : MonoBehaviour
{
    [Header("Match")]
    [SerializeField] private bool playAgainstAI = true;
    [SerializeField, Range(1, 4)] private int aiDepth = 2;
    [SerializeField] private float squareSize = 1f;
    private readonly ChessPosition position = new ChessPosition();
    private readonly GameObject[] pieceViews = new GameObject[64];
    private readonly Renderer[] tileRenderers = new Renderer[64];
    private readonly Material[] originalTileMaterials = new Material[64];
    private readonly List<GameObject> markers = new List<GameObject>();
    private readonly List<string> moveLog = new List<string>();
    private readonly Dictionary<string, int> repetition = new Dictionary<string, int>();
    private readonly List<string> positionHistory = new List<string>();
    private Camera gameCamera;
    private GameObject arenaRoot;
    private Light arenaLight;
    private int arenaIndex;
    private Material lightMat, darkMat, whiteMat, blackMat, goldMat, moveMat, captureMat;
    private int selectedSquare = -1;
    private List<ChessMove> selectedMoves = new List<ChessMove>();
    private string status = "ХОД БЕЛЫХ";
    private string gameResult = "*";
    private bool busy;
    private bool gameOver;
    private bool draggingCamera;
    private bool promotionPending;
    private int promotionFrom, promotionTo;
    private Vector2 logScroll;
    private bool showMoveLog;
    private bool showAnalysis;
    private ChessGameAnalysis analysisReport;
    private string analysisStatus = "";
    private Vector3 cameraTarget = Vector3.zero;
    private float cameraDistance = 11f;
    private float cameraYaw;
    private float cameraPitch = 48f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectOfType<ChessBattlefieldGame>() != null) return;
        new GameObject("CHESS BATTLEFIELD Runtime").AddComponent<ChessBattlefieldGame>();
    }

    private void Start()
    {
        CreateMaterials(); CreateCamera(); CreateBoard(); CreateLighting();
        bool restored = LoadSavedGame();
        ApplyArenaTheme(); CreateArena(); CreatePieces();
        if (!restored) { RecordPosition(); UpdateStatus(); }
        else if (gameOver) { if (string.IsNullOrEmpty(status)) UpdateStatus(); }
        else UpdateStatus();
        if (!gameOver && playAgainstAI && position.Turn == Side.Black) StartCoroutine(ComputerTurn());
    }

    private void Update()
    {
        if (busy || gameOver || promotionPending) return;
        if (playAgainstAI && position.Turn == Side.Black) return;
        if (Input.touchCount >= 2)
        {
            Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
            Vector2 drag = (a.deltaPosition + b.deltaPosition) * .5f;
            cameraYaw += drag.x * .16f; cameraPitch = Mathf.Clamp(cameraPitch - drag.y * .16f, 25f, 80f);
            float previous = Vector2.Distance(a.position - a.deltaPosition, b.position - b.deltaPosition);
            float current = Vector2.Distance(a.position, b.position);
            cameraDistance = Mathf.Clamp(cameraDistance + (previous - current) * .008f, 7f, 15f); UpdateCamera(); return;
        }
        if (Input.touchCount == 1) { if (Input.GetTouch(0).phase == TouchPhase.Began) HandleBoardInput(Input.GetTouch(0).position); }
        else
        {
            if (Input.GetMouseButtonDown(1)) draggingCamera = true;
            if (Input.GetMouseButtonUp(1)) draggingCamera = false;
            if (draggingCamera) { cameraYaw += Input.GetAxis("Mouse X") * 3f; cameraPitch = Mathf.Clamp(cameraPitch - Input.GetAxis("Mouse Y") * 3f, 25f, 80f); UpdateCamera(); }
            else if (Input.GetMouseButtonDown(0)) HandleBoardInput(Input.mousePosition);
        }
        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) > 0.01f) { cameraDistance = Mathf.Clamp(cameraDistance - wheel * 0.7f, 7f, 15f); UpdateCamera(); }
    }

    private void HandleBoardInput(Vector2 screen)
    {
        float guiY = Screen.height - screen.y;
        float uiScale = Mathf.Clamp(Screen.width / 1000f, .65f, 1.25f);
        float logicalGuiY = guiY / uiScale;
        if (guiY < 105f || guiY > Screen.height - 90f || (Screen.width > Screen.height && screen.x > Screen.width - 205f && guiY > 100f)) return;
        if ((showMoveLog || showAnalysis) && Screen.height > Screen.width && logicalGuiY >= 100f && logicalGuiY <= 420f) return;
        Ray ray = gameCamera.ScreenPointToRay(screen);
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return;
        int square = hit.collider.GetComponent<BoardSquare>()?.Index ?? hit.collider.GetComponentInParent<BoardPiece>()?.Index ?? -1;
        if (square < 0) return;
        int occupant = position[square];
        if (selectedSquare >= 0 && selectedMoves.Exists(m => m.To == square))
        {
            var promotions = selectedMoves.FindAll(m => m.To == square && m.Promotion != PieceKind.None);
            if (promotions.Count > 0)
            {
                promotionPending = true; promotionFrom = selectedSquare; promotionTo = square;
                status = "ВЫБЕРИТЕ ПРЕВРАЩЕНИЕ"; return;
            }
            ChessMove move = selectedMoves.Find(m => m.To == square);
            StartCoroutine(PlayMove(move)); return;
        }
        if (occupant != 0 && System.Math.Sign(occupant) == (int)position.Turn)
        {
            selectedSquare = square; selectedMoves = position.GetLegalMovesFrom(square); RefreshHighlights();
        }
        else ClearSelection();
    }

    private IEnumerator PlayMove(ChessMove move)
    {
        busy = true;
        int from = move.From, to = move.To;
        GameObject attacker = pieceViews[from], victim = pieceViews[to];
        int movingPiece = position[from]; Side movingSide = position.Turn;
        int capturedSquare = (System.Math.Abs(movingPiece) == 1 && to == position.EnPassantSquare && position[to] == 0) ? to - 8 * (int)movingSide : to;
        if (capturedSquare != to) victim = pieceViews[capturedSquare];
        if (victim != null)
        {
            Vector3 savedCameraTarget = cameraTarget; float savedCameraDistance = cameraDistance;
            cameraTarget = (SquarePosition(from) + SquarePosition(to)) * .5f; cameraDistance = Mathf.Min(cameraDistance, 8.6f); UpdateCamera();
            if (victim != null) victim.transform.localScale *= 0.9f;
            yield return StartCoroutine(PlayCaptureSequence(attacker, victim, movingPiece, position[capturedSquare], from, to));
            Destroy(victim); pieceViews[capturedSquare] = null;
            cameraTarget = savedCameraTarget; cameraDistance = savedCameraDistance; UpdateCamera();
        }
        if (attacker != null) yield return StartCoroutine(AnimatePieceTravel(attacker, movingPiece, from, to));
        string san = ChessNotation.ToSan(position, move);
        bool made = position.TryMakeMove(move);
        if (made)
        {
            pieceViews[to] = attacker; pieceViews[from] = null;
            attacker.GetComponent<BoardPiece>().Index = to;
            attacker.transform.position = SquarePosition(to);
            if (System.Math.Abs(movingPiece) == 6 && System.Math.Abs(to - from) == 2) yield return StartCoroutine(AnimateCastleRook(from, to));
            if (move.Promotion != PieceKind.None) { Destroy(attacker); pieceViews[to] = CreatePieceView(position[to], to); yield return StartCoroutine(AnimatePromotion(pieceViews[to], position[to])); }
            moveLog.Add((movingSide == Side.White ? "Белые: " : "Чёрные: ") + san);
        }
        if (made) RecordPosition();
        ClearSelection(); UpdateStatus(); SaveGame(); busy = false;
        if (!gameOver && playAgainstAI && position.Turn == Side.Black) StartCoroutine(ComputerTurn());
    }

    private IEnumerator ComputerTurn()
    {
        busy = true; status = "КОМПЬЮТЕР ДУМАЕТ…"; yield return new WaitForSeconds(0.35f);
        ChessPosition searchPosition = position.Clone(); int searchDepth = aiDepth;
        var search = Task.Run(() => new ChessAi().FindBestMove(searchPosition, searchDepth));
        while (!search.IsCompleted) yield return null;
        if (search.IsFaulted) { status = "ОШИБКА ИИ — НАЖМИТЕ НОВУЮ ПАРТИЮ"; busy = false; yield break; }
        ChessMove move = search.Result;
        if (position.GetLegalMoves().Contains(move))
        {
            int from = move.From, to = move.To; int movingPiece = position[from]; Side movingSide = position.Turn;
            int capturedSquare = (System.Math.Abs(movingPiece) == 1 && to == position.EnPassantSquare && position[to] == 0) ? to - 8 * (int)movingSide : to;
            GameObject mover = pieceViews[from], victim = pieceViews[capturedSquare];
            if (victim != null && mover != null)
            {
                Vector3 savedTarget = cameraTarget; float savedDistance = cameraDistance;
                cameraTarget = (SquarePosition(from) + SquarePosition(to)) * .5f; cameraDistance = Mathf.Min(cameraDistance, 8.6f); UpdateCamera();
                victim.transform.localScale *= .9f;
                yield return StartCoroutine(PlayCaptureSequence(mover, victim, movingPiece, position[capturedSquare], from, to));
                Destroy(victim); cameraTarget = savedTarget; cameraDistance = savedDistance; UpdateCamera();
            }
            if (victim != null) pieceViews[capturedSquare] = null;
            if (mover != null) yield return StartCoroutine(AnimatePieceTravel(mover, movingPiece, from, to));
            pieceViews[to] = mover; pieceViews[from] = null;
            string san = ChessNotation.ToSan(position, move);
            position.TryMakeMove(move); mover.GetComponent<BoardPiece>().Index = to; mover.transform.position = SquarePosition(to);
            if (System.Math.Abs(movingPiece) == 6 && System.Math.Abs(to - from) == 2) yield return StartCoroutine(AnimateCastleRook(from, to));
            if (move.Promotion != PieceKind.None) { Destroy(mover); pieceViews[to] = CreatePieceView(position[to], to); yield return StartCoroutine(AnimatePromotion(pieceViews[to], position[to])); }
            moveLog.Add("Чёрные: " + san);
        }
        RecordPosition(); UpdateStatus(); SaveGame(); busy = false;
    }

    private void RecordPosition()
    {
        string fen = position.ToFen(); positionHistory.Add(fen);
        string key = position.RepetitionKey(); repetition[key] = repetition.TryGetValue(key, out int count) ? count + 1 : 1;
    }

    private IEnumerator PlayCaptureSequence(GameObject attacker, GameObject victim, int movingPiece, int capturedPiece, int from, int to)
    {
        GameObject prefab = Resources.Load<GameObject>("BattleKnight");
        if (prefab == null)
        {
            yield return StartCoroutine(CaptureLunge(attacker, victim, movingPiece, from, to));
            yield return StartCoroutine(CaptureImpact(SquarePosition(to), movingPiece));
            yield break;
        }

        Vector3 attackPosition = SquarePosition(from) + Vector3.up * .02f;
        Vector3 defendPosition = SquarePosition(to) + Vector3.up * .02f;
        Quaternion attackFacing = movingPiece > 0 ? Quaternion.Euler(0f, 0f, 0f) : Quaternion.Euler(0f, 180f, 0f);
        Quaternion defendFacing = movingPiece > 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(0f, 0f, 0f);
        GameObject attackerWarrior = Instantiate(prefab, attackPosition, attackFacing);
        GameObject defenderWarrior = Instantiate(prefab, defendPosition, defendFacing);
        attackerWarrior.name = "Battle Fighter — Attacker";
        defenderWarrior.name = "Battle Fighter — Defender";
        attackerWarrior.transform.localScale = Vector3.one * .58f;
        defenderWarrior.transform.localScale = Vector3.one * .58f;
        TintWarrior(attackerWarrior, movingPiece > 0);
        TintWarrior(defenderWarrior, capturedPiece > 0);

        BattleWarriorAnimator attackAnimation = attackerWarrior.GetComponent<BattleWarriorAnimator>();
        if (attackAnimation == null) attackAnimation = attackerWarrior.AddComponent<BattleWarriorAnimator>();
        BattleWarriorAnimator defendAnimation = defenderWarrior.GetComponent<BattleWarriorAnimator>();
        if (defendAnimation == null) defendAnimation = defenderWarrior.AddComponent<BattleWarriorAnimator>();

        int attackKind = System.Math.Abs(movingPiece);
        Coroutine attack = StartCoroutine(attackAnimation.PlayAttack(attackKind));
        if (attackKind == 3)
        {
            // The bishop is a sniper: hold aim first, then the tracer and target reaction happen together.
            float aimWait = 0f;
            while (aimWait < .70f) { aimWait += Time.deltaTime; yield return null; }
            yield return StartCoroutine(PlaySniperTracer(attackPosition + Vector3.up * .86f, defendPosition + Vector3.up * .72f));
            Coroutine sniperDefeat = StartCoroutine(defendAnimation.PlayDefeat((defendPosition - attackPosition).normalized));
            yield return attack;
            yield return sniperDefeat;
        }
        else
        {
            Coroutine defend = StartCoroutine(defendAnimation.PlayDefeat((defendPosition - attackPosition).normalized));
            yield return attack;
            yield return defend;
        }
        yield return StartCoroutine(CaptureImpact(SquarePosition(to), movingPiece));
        Destroy(attackerWarrior);
        Destroy(defenderWarrior);
    }

    private IEnumerator PlaySniperTracer(Vector3 start, Vector3 end)
    {
        Material tracerMat = new Material(Shader.Find("Standard"));
        tracerMat.color = new Color(1f, .72f, .22f);
        GameObject muzzle = CreatePrimitive(null, PrimitiveType.Sphere, start, Vector3.one * .18f, tracerMat);
        float elapsed = 0f;
        while (elapsed < .12f)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / .12f);
            muzzle.transform.localScale = Vector3.one * (.18f * (1f - p));
            yield return null;
        }
        Destroy(muzzle);
        GameObject[] streak = new GameObject[5];
        for (int i = 0; i < streak.Length; i++)
            streak[i] = CreatePrimitive(null, PrimitiveType.Sphere, start, Vector3.one * (i == 0 ? .075f : .045f), tracerMat);
        elapsed = 0f;
        while (elapsed < .16f)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / .16f);
            for (int i = 0; i < streak.Length; i++)
            {
                float offset = i * .075f;
                float q = Mathf.Clamp01(p - offset);
                streak[i].transform.position = Vector3.Lerp(start, end, q);
                streak[i].transform.localScale = Vector3.one * ((i == 0 ? .075f : .045f) * (1f - q * .55f));
            }
            yield return null;
        }
        for (int i = 0; i < streak.Length; i++) Destroy(streak[i]);
        Destroy(tracerMat);
    }

    private void TintWarrior(GameObject warrior, bool white)
    {
        Renderer[] renderers = warrior.GetComponentsInChildren<Renderer>(true);
        Color tint = white ? new Color(.88f, .84f, .73f) : new Color(.16f, .19f, .25f);
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            Material material = renderer.material;
            material.color = Color.Lerp(material.color, tint, .58f);
        }
    }

    private IEnumerator CaptureLunge(GameObject attacker, GameObject victim, int movingPiece, int from, int to)
    {
        // Three-beat clash: anticipation, faction-piece-specific strike, then a decisive finishing hit.
        // This is a transform-driven fallback that works before skinned fighter rigs are installed.
        int kind = System.Math.Abs(movingPiece);
        Vector3 home = SquarePosition(from);
        Vector3 target = SquarePosition(to) + Vector3.up * .48f;
        Vector3 direction = (target - home).normalized;
        Vector3 sideStep = Vector3.Cross(direction, Vector3.up).normalized;
        float duration = kind == 4 ? .52f : kind == 5 ? .38f : kind == 2 ? .48f : .43f;
        float arc = kind == 2 ? .82f : kind == 6 ? .28f : kind == 4 ? .10f : .22f;
        float lean = kind == 4 ? -22f : kind == 5 ? 28f : kind == 2 ? -34f : 16f;
        Vector3 victimHome = victim != null ? victim.transform.position : target;
        Quaternion attackerHomeRotation = attacker.transform.rotation;
        Quaternion victimHomeRotation = victim != null ? victim.transform.rotation : Quaternion.identity;
        float elapsed = 0f;

        // Anticipation: pull back and lean into the attack.
        while (elapsed < .11f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / .11f);
            attacker.transform.position = Vector3.Lerp(home, home - direction * .16f + Vector3.up * .06f, t);
            attacker.transform.rotation = Quaternion.Euler(0f, lean * .35f * t, -lean * .25f * t) * attackerHomeRotation;
            yield return null;
        }

        // First exchange: knights leap, bishops sweep, queens/rooks drive forward.
        elapsed = 0f;
        while (elapsed < duration * .55f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / (duration * .55f));
            Vector3 p = Vector3.Lerp(home, target - direction * .22f + sideStep * (kind == 2 ? .08f : .025f), t);
            p.y += arc * (float)System.Math.Sin(t * System.Math.PI);
            attacker.transform.position = p;
            attacker.transform.rotation = Quaternion.Euler(lean * (1f - t), 0f, -lean * .45f * (1f - t)) * attackerHomeRotation;
            if (victim != null)
            {
                float recoil = t * .13f;
                victim.transform.position = victimHome + sideStep * recoil;
                victim.transform.rotation = Quaternion.Euler(0f, 0f, -lean * .18f * t) * victimHomeRotation;
            }
            yield return null;
        }

        // Impact: sharp forward strike and visible golden hit sparks.
        Vector3 impactPoint = target;
        GameObject[] sparks = new GameObject[5];
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = CreatePrimitive(null, PrimitiveType.Sphere, impactPoint + Vector3.up * .62f, Vector3.one * .10f, goldMat);
        }
        elapsed = 0f;
        while (elapsed < .12f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / .12f);
            attacker.transform.position = Vector3.Lerp(target - direction * .22f, target, t);
            attacker.transform.rotation = Quaternion.Euler(-lean * .25f * (1f - t), 0f, 0f) * attackerHomeRotation;
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = (float)i * 1.2566f + t * .7f;
                Vector3 offset = new Vector3((float)System.Math.Cos(angle), .15f + t * .38f, (float)System.Math.Sin(angle)) * (.12f + t * .48f);
                sparks[i].transform.position = impactPoint + offset;
                sparks[i].transform.localScale = Vector3.one * (.10f * (1f - t * .65f));
            }
            if (victim != null)
            {
                victim.transform.position = victimHome + direction * (.12f + t * .18f) + Vector3.up * (.08f * t);
                victim.transform.rotation = Quaternion.Euler(0f, 0f, -lean * .35f * t) * victimHomeRotation;
            }
            yield return null;
        }
        for (int i = 0; i < sparks.Length; i++) if (sparks[i] != null) Destroy(sparks[i]);

        // Finisher: the captured piece is knocked away while the attacker claims its square.
        elapsed = 0f;
        while (elapsed < .16f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / .16f);
            attacker.transform.position = Vector3.Lerp(target, target + Vector3.up * .04f, t);
            if (victim != null)
            {
                victim.transform.position = victimHome + direction * (.30f + t * .20f) + Vector3.up * (.12f * (float)System.Math.Sin(t * System.Math.PI));
                victim.transform.rotation = Quaternion.Euler(0f, 0f, -lean * (.35f + t * .35f)) * victimHomeRotation;
            }
            yield return null;
        }
        attacker.transform.position = target;
        attacker.transform.rotation = attackerHomeRotation;
    }

    private IEnumerator CaptureImpact(Vector3 point, int movingPiece)
    {
        int kind = System.Math.Abs(movingPiece);
        Color burstColor = kind == 3 ? new Color(1f, .58f, .16f) :
                           kind == 2 ? new Color(.25f, .78f, 1f) :
                           kind == 4 ? new Color(1f, .42f, .12f) :
                           kind == 5 ? new Color(1f, .76f, .22f) :
                           kind == 6 ? new Color(.9f, .9f, 1f) : new Color(.95f, .24f, .18f);
        Material burstMaterial = new Material(Shader.Find("Standard")); burstMaterial.color = burstColor;
        GameObject shockwave = CreatePrimitive(null, PrimitiveType.Cylinder, point + Vector3.up * 0.045f, new Vector3(0.12f, 0.018f, 0.12f), burstMaterial);
        GameObject[] sparks = new GameObject[8];
        for (int i = 0; i < sparks.Length; i++)
            sparks[i] = CreatePrimitive(null, PrimitiveType.Sphere, point + Vector3.up * .35f, Vector3.one * .09f, burstMaterial);
        float elapsed = 0f;
        while (elapsed < 0.34f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.34f);
            shockwave.transform.localScale = Vector3.Lerp(new Vector3(0.12f, 0.018f, 0.12f), new Vector3(kind == 4 ? 1.3f : 1.05f, 0.012f, kind == 4 ? 1.3f : 1.05f), t);
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = i * .785398f + t * (kind == 5 ? 2.2f : 1.1f);
                float radius = .12f + t * (kind == 3 ? .95f : kind == 4 ? .82f : .62f);
                sparks[i].transform.position = point + new Vector3((float)System.Math.Cos(angle) * radius, .12f + t * .55f, (float)System.Math.Sin(angle) * radius);
                sparks[i].transform.localScale = Vector3.one * (.09f * (1f - t * .78f));
            }
            yield return null;
        }
        Destroy(shockwave);
        for (int i = 0; i < sparks.Length; i++) Destroy(sparks[i]);
        Destroy(burstMaterial);
    }

    private IEnumerator AnimateCastleRook(int kingFrom, int kingTo)
    {
        int rookFrom = kingTo > kingFrom ? kingFrom + 3 : kingFrom - 4;
        int rookTo = kingTo > kingFrom ? kingFrom + 1 : kingFrom - 1;
        GameObject rook = pieceViews[rookFrom]; pieceViews[rookFrom] = null; pieceViews[rookTo] = rook;
        if (rook != null)
        {
            BoardPiece tag = rook.GetComponent<BoardPiece>();
            if (tag != null) tag.Index = rookTo;
            yield return StartCoroutine(AnimatePieceTravel(rook, (int)PieceKind.Rook, rookFrom, rookTo));
        }
    }

    private IEnumerator AnimatePromotion(GameObject promoted, int piece)
    {
        if (promoted == null) yield break;
        Vector3 fullScale = promoted.transform.localScale;
        promoted.transform.localScale = Vector3.one * .04f;
        float elapsed = 0f;
        while (elapsed < .38f)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / .38f);
            float eased = 1f - (1f - p) * (1f - p);
            promoted.transform.localScale = fullScale * eased;
            promoted.transform.rotation = Quaternion.Euler(0f, 240f * (1f - p), 0f);
            yield return null;
        }
        promoted.transform.localScale = fullScale;
        promoted.transform.rotation = Quaternion.identity;
        yield return StartCoroutine(CaptureImpact(promoted.transform.position, piece));
    }

    private void UpdateStatus()
    {
        if (position.IsCheckmate()) { gameOver = true; gameResult = position.Turn == Side.White ? "0-1" : "1-0"; status = position.Turn == Side.White ? "МАТ — ПОБЕДИЛИ ЧЁРНЫЕ" : "МАТ — ПОБЕДИЛИ БЕЛЫЕ"; }
        else if (position.IsStalemate() || position.IsDrawBySeventyFiveMoveRule() || position.IsInsufficientMaterial() || (repetition.TryGetValue(position.RepetitionKey(), out int repetitions) && repetitions >= 5)) { gameOver = true; gameResult = "1/2-1/2"; status = "НИЧЬЯ"; }
        else { gameResult = "*"; status = (position.Turn == Side.White ? "ХОД БЕЛЫХ" : "ХОД ЧЁРНЫХ") + (position.IsInCheck(position.Turn) ? "  •  ШАХ" : ""); }
    }

    private void CreateBoard()
    {
        var root = new GameObject("Battlefield Chessboard");
        for (int r = 0; r < 8; r++) for (int f = 0; f < 8; f++)
        {
            int index = ChessMove.Square(f, r); var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = $"Square_{(char)('a' + f)}{r + 1}"; tile.transform.SetParent(root.transform);
            tile.transform.position = SquarePosition(index) + Vector3.down * 0.13f; tile.transform.localScale = new Vector3(squareSize, 0.26f, squareSize);
            var renderer = tile.GetComponent<Renderer>(); renderer.sharedMaterial = ((f + r) & 1) == 0 ? lightMat : darkMat;
            tileRenderers[index] = renderer; originalTileMaterials[index] = renderer.sharedMaterial;
            tile.AddComponent<BoardSquare>().Index = index;
        }
        var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube); plinth.name = "Obsidian Plinth"; plinth.transform.position = new Vector3(0, -0.34f, 0); plinth.transform.localScale = new Vector3(8.35f, 0.18f, 8.35f); plinth.GetComponent<Renderer>().sharedMaterial = darkMat;
    }

    private void CreatePieces()
    {
        for (int sq = 0; sq < 64; sq++) if (position[sq] != 0) pieceViews[sq] = CreatePieceView(position[sq], sq);
    }

    private GameObject CreatePieceView(int piece, int square)
    {
        int kind = System.Math.Abs(piece); bool white = piece > 0;
        string faction = white ? "Ivory" : "Obsidian";
        string pieceName = ((PieceKind)kind).ToString();
        GameObject prefab = Resources.Load<GameObject>("ChessPieces/" + faction + "_" + pieceName);
        GameObject root;
        if (prefab != null)
        {
            root = Instantiate(prefab, SquarePosition(square), Quaternion.identity);
            root.name = faction + "_" + pieceName;
        }
        else
        {
            Material mat = white ? whiteMat : blackMat;
            root = new GameObject(faction + "_" + pieceName);
            root.transform.position = SquarePosition(square);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .13f, 0), new Vector3(.38f, .13f, .38f), mat);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .13f, 0), new Vector3(.405f, .035f, .405f), goldMat);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .29f, 0), new Vector3(.29f, .23f, .29f), mat);
            CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .43f, 0), new Vector3(.255f, .035f, .255f), goldMat);
            switch ((PieceKind)kind)
            {
                case PieceKind.Pawn:
                    CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .51f, 0), new Vector3(.16f, .06f, .16f), goldMat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, .68f, 0), new Vector3(.25f, .25f, .25f), mat); break;
                case PieceKind.Rook:
                    CreatePrimitive(root.transform, PrimitiveType.Cube, new Vector3(0, .65f, 0), new Vector3(.43f, .48f, .43f), mat);
                    for (int i = 0; i < 4; i++) CreatePrimitive(root.transform, PrimitiveType.Cube, new Vector3((i % 2 == 0 ? -.15f : .15f), .93f, (i < 2 ? -.15f : .15f)), new Vector3(.13f, .15f, .13f), goldMat); break;
                case PieceKind.Knight:
                    var horse = CreatePrimitive(root.transform, PrimitiveType.Capsule, new Vector3(0, .70f, -.02f), new Vector3(.25f, .40f, .22f), mat); horse.transform.localRotation = Quaternion.Euler(0, 0, -18f);
                    var horseNeck = CreatePrimitive(root.transform, PrimitiveType.Capsule, new Vector3(0, .88f, .12f), new Vector3(.15f, .28f, .15f), mat); horseNeck.transform.localRotation = Quaternion.Euler(-22f, 0, -18f);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, 1.02f, .20f), new Vector3(.19f, .20f, .18f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, .97f, .31f), new Vector3(.13f, .11f, .14f), goldMat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(-.085f, 1.16f, .16f), new Vector3(.055f, .12f, .06f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(.085f, 1.16f, .16f), new Vector3(.055f, .12f, .06f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, .83f, -.13f), new Vector3(.16f, .27f, .13f), goldMat); break;
                case PieceKind.Bishop:
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, .72f, 0), new Vector3(.26f, .39f, .26f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .94f, 0), new Vector3(.15f, .07f, .15f), goldMat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, 1.08f, 0), new Vector3(.15f, .22f, .15f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, 1.27f, 0), new Vector3(.07f, .16f, .07f), goldMat); break;
                case PieceKind.Queen:
                    CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .68f, 0), new Vector3(.23f, .34f, .23f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .96f, 0), new Vector3(.29f, .06f, .29f), goldMat);
                    CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3(0, 1.08f, 0), new Vector3(.19f, .19f, .19f), goldMat);
                    for (int i = 0; i < 6; i++) { float a = i * 1.0472f; CreatePrimitive(root.transform, PrimitiveType.Sphere, new Vector3((float)System.Math.Sin(a) * .24f, 1.08f, (float)System.Math.Cos(a) * .24f), new Vector3(.075f, .11f, .075f), goldMat); } break;
                case PieceKind.King:
                    CreatePrimitive(root.transform, PrimitiveType.Cylinder, new Vector3(0, .7f, 0), new Vector3(.25f, .39f, .25f), mat);
                    CreatePrimitive(root.transform, PrimitiveType.Cube, new Vector3(0, 1.16f, 0), new Vector3(.12f, .42f, .12f), goldMat);
                    CreatePrimitive(root.transform, PrimitiveType.Cube, new Vector3(0, 1.18f, 0), new Vector3(.32f, .12f, .12f), goldMat); break;
            }
        }
        if (root.GetComponent<BoardPiece>() == null) root.AddComponent<BoardPiece>();
        root.GetComponent<BoardPiece>().Index = square;
        if (root.GetComponent<CapsuleCollider>() == null)
        {
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0, .52f, 0); collider.height = 1.15f; collider.radius = .34f;
        }
        if (root.GetComponent<ChessPieceIdleAnimator>() == null) root.AddComponent<ChessPieceIdleAnimator>();
        root.transform.localScale = Vector3.one * .62f;
        return root;
    }

    private IEnumerator AnimatePieceTravel(GameObject mover, int movingPiece, int from, int to)
    {
        if (mover == null) yield break;
        ChessPieceIdleAnimator idle = mover.GetComponent<ChessPieceIdleAnimator>();
        if (idle != null) idle.enabled = false;
        Vector3 start = mover.transform.position;
        Vector3 finish = SquarePosition(to);
        int kind = System.Math.Abs(movingPiece);
        float duration = kind == 2 ? .46f : kind == 5 ? .34f : kind == 6 ? .40f : kind == 4 ? .38f : kind == 3 ? .36f : .30f;
        float arc = kind == 2 ? .52f : kind == 5 ? .16f : kind == 6 ? .12f : kind == 4 ? .07f : .045f;
        Quaternion startRotation = mover.transform.rotation;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            float eased = p * p * (3f - 2f * p);
            mover.transform.position = Vector3.Lerp(start, finish, eased) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * arc);
            if (kind == 2) mover.transform.rotation = Quaternion.Euler(0f, (movingPiece > 0 ? 1f : -1f) * 360f * p, 0f) * startRotation;
            else if (kind == 5) mover.transform.rotation = Quaternion.Euler(0f, 18f * Mathf.Sin(p * Mathf.PI), 0f) * startRotation;
            yield return null;
        }
        mover.transform.position = finish;
        mover.transform.rotation = startRotation;
        if (idle != null) idle.enabled = true;
    }

    private GameObject CreatePrimitive(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type); go.transform.SetParent(parent, false); go.transform.localPosition = localPos; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat;
        var collider = go.GetComponent<Collider>(); if (collider != null) Destroy(collider); return go;
    }

    private Vector3 SquarePosition(int square) => new Vector3(ChessMove.File(square) - 3.5f, .02f, ChessMove.Rank(square) - 3.5f);
    private void RefreshHighlights()
    {
        ClearMarkers(); for (int i = 0; i < 64; i++) tileRenderers[i].sharedMaterial = originalTileMaterials[i];
        if (selectedSquare >= 0) tileRenderers[selectedSquare].sharedMaterial = goldMat;
        foreach (var m in selectedMoves)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder); marker.name = "Legal Move Marker"; marker.transform.position = SquarePosition(m.To) + Vector3.up * .03f; marker.transform.localScale = new Vector3(.32f, .025f, .32f); marker.GetComponent<Renderer>().sharedMaterial = position[m.To] == 0 ? moveMat : captureMat; Destroy(marker.GetComponent<Collider>()); markers.Add(marker);
        }
    }
    private void ClearMarkers() { foreach (var m in markers) if (m != null) Destroy(m); markers.Clear(); }
    private void ClearSelection() { selectedSquare = -1; selectedMoves.Clear(); ClearMarkers(); for (int i = 0; i < 64; i++) tileRenderers[i].sharedMaterial = originalTileMaterials[i]; }

    private void CreateCamera()
    {
        gameCamera = Camera.main; if (gameCamera == null) { var go = new GameObject("Main Camera"); go.tag = "MainCamera"; gameCamera = go.AddComponent<Camera>(); }
        gameCamera.clearFlags = CameraClearFlags.SolidColor; gameCamera.backgroundColor = new Color(.018f, .024f, .038f);
        UpdateCamera();
    }
    private void UpdateCamera() { if (gameCamera == null) return; float aspect = Mathf.Max(.4f, (float)Screen.width / Screen.height); float horizontalFov = 48f; gameCamera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(horizontalFov * .5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg; Vector3 orbit = Quaternion.Euler(cameraPitch, cameraYaw, 0f) * Vector3.back * cameraDistance; gameCamera.transform.position = cameraTarget + orbit; gameCamera.transform.LookAt(cameraTarget); }
    private void CreateArena()
    {
        if (arenaRoot != null) Destroy(arenaRoot);
        arenaRoot = new GameObject("Arena — " + ArenaLabel());
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Arena Floor"; floor.transform.SetParent(arenaRoot.transform, false); floor.transform.position = new Vector3(0, -.55f, 0);
        floor.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
        floor.GetComponent<Renderer>().sharedMaterial = darkMat;
        var floorCollider = floor.GetComponent<Collider>(); if (floorCollider != null) Destroy(floorCollider);
        var arena = new GameObject("Arena Pillars"); arena.transform.SetParent(arenaRoot.transform, false);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
        {
            var pillar = new GameObject("Arena Landmark"); pillar.transform.SetParent(arena.transform);
            pillar.transform.position = new Vector3(x * 5.35f, 0f, z * 5.35f);
            if (arenaIndex == 1)
            {
                CreatePrimitive(pillar.transform, PrimitiveType.Cube, new Vector3(0, .28f, 0), new Vector3(1.05f, .55f, 1.05f), darkMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cube, new Vector3(0, 1.45f, 0), new Vector3(.68f, 1.9f, .68f), darkMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cube, new Vector3(0, 2.48f, 0), new Vector3(.9f, .18f, .9f), goldMat);
                for (int bx = -1; bx <= 1; bx += 2) for (int bz = -1; bz <= 1; bz += 2)
                    CreatePrimitive(pillar.transform, PrimitiveType.Cube, new Vector3(bx * .31f, 2.75f, bz * .31f), new Vector3(.22f, .42f, .22f), darkMat);
            }
            else if (arenaIndex == 2)
            {
                CreatePrimitive(pillar.transform, PrimitiveType.Cylinder, new Vector3(0, 1.25f, 0), new Vector3(.36f, 1.35f, .36f), darkMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cylinder, new Vector3(0, .16f, 0), new Vector3(.48f, .1f, .48f), goldMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Sphere, new Vector3(0, 2.72f, 0), new Vector3(.28f, .62f, .28f), goldMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cube, new Vector3(0, 2.25f, 0), new Vector3(.16f, .9f, .16f), darkMat);
            }
            else
            {
                CreatePrimitive(pillar.transform, PrimitiveType.Cylinder, new Vector3(0, 1.35f, 0), new Vector3(.42f, 1.45f, .42f), darkMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cylinder, new Vector3(0, .18f, 0), new Vector3(.52f, .12f, .52f), goldMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cylinder, new Vector3(0, 2.72f, 0), new Vector3(.52f, .12f, .52f), goldMat);
                CreatePrimitive(pillar.transform, PrimitiveType.Cube, new Vector3(0, 2.98f, 0), new Vector3(.62f, .18f, .62f), darkMat);
            }
        }
    }

    private void CreateLighting()
    {
        var lightGo = new GameObject("Battlefield Key Light"); arenaLight = lightGo.AddComponent<Light>(); arenaLight.type = LightType.Directional; arenaLight.intensity = 1.45f; arenaLight.shadows = LightShadows.Soft; arenaLight.shadowStrength = .78f; lightGo.transform.rotation = Quaternion.Euler(48, -32, 0);
        RenderSettings.fog = true;
    }
    private string ArenaLabel()
    {
        switch (arenaIndex)
        {
            case 1: return "АРЕНА: ЗАМОК";
            case 2: return "АРЕНА: СНЕГ";
            default: return "АРЕНА: ТЬМА";
        }
    }

    private void NextArena()
    {
        arenaIndex = (arenaIndex + 1) % 3;
        ApplyArenaTheme();
        CreateArena();
        SaveGame();
    }

    private void ApplyArenaTheme()
    {
        if (lightMat == null || darkMat == null || goldMat == null) return;
        if (arenaIndex == 1)
        {
            lightMat.color = new Color(.64f, .57f, .45f); darkMat.color = new Color(.14f, .12f, .11f); goldMat.color = new Color(.78f, .55f, .22f);
            RenderSettings.ambientLight = new Color(.28f, .24f, .20f); RenderSettings.fogColor = new Color(.055f, .043f, .032f); RenderSettings.fogDensity = .014f;
            if (arenaLight != null) arenaLight.color = new Color(1f, .83f, .64f);
        }
        else if (arenaIndex == 2)
        {
            lightMat.color = new Color(.82f, .89f, .96f); darkMat.color = new Color(.17f, .29f, .41f); goldMat.color = new Color(.38f, .65f, .82f);
            RenderSettings.ambientLight = new Color(.48f, .57f, .68f); RenderSettings.fogColor = new Color(.55f, .68f, .79f); RenderSettings.fogDensity = .008f;
            if (arenaLight != null) arenaLight.color = new Color(.72f, .84f, 1f);
        }
        else
        {
            lightMat.color = new Color(.67f, .61f, .5f); darkMat.color = new Color(.055f, .07f, .1f); goldMat.color = new Color(.72f, .48f, .17f);
            RenderSettings.ambientLight = new Color(.22f, .24f, .3f); RenderSettings.fogColor = new Color(.035f, .045f, .065f); RenderSettings.fogDensity = .012f;
            if (arenaLight != null) arenaLight.color = Color.white;
        }
    }

    private void CreateMaterials()
    {
        lightMat = Mat(new Color(.67f, .61f, .5f), .2f, .25f); darkMat = Mat(new Color(.055f, .07f, .1f), .65f, .25f);
        whiteMat = Mat(new Color(.83f, .8f, .7f), .75f, .3f); blackMat = Mat(new Color(.13f, .17f, .23f), .85f, .25f);
        goldMat = Mat(new Color(.72f, .48f, .17f), .8f, .25f); moveMat = Mat(new Color(.15f, .65f, .42f), .1f, .2f); captureMat = Mat(new Color(.75f, .2f, .16f), .1f, .2f);
    }
    private Material Mat(Color color, float metallic, float smooth)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); var m = new Material(shader); m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); return m;
    }

    private void OnGUI()
    {
        float scale = Mathf.Clamp(Screen.width / 1000f, .65f, 1.25f); GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
        float w = Screen.width / scale, h = Screen.height / scale;
        GUI.color = new Color(.025f, .035f, .055f, .94f); GUI.Box(new Rect(18, 18, w - 36, 76), GUIContent.none); GUI.color = Color.white;
        GUIStyle title = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.9f, .78f, .52f) } };
        bool compact = Screen.height > Screen.width || w < 850f;
        GUI.Label(new Rect(28, 22, compact ? w - 180 : 460, 34), "CHESS: BATTLEFIELD", title);
        GUIStyle state = new GUIStyle(GUI.skin.label) { fontSize = compact ? 14 : 17, fontStyle = FontStyle.Bold, alignment = compact ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, normal = { textColor = Color.white } };
        if (compact)
        {
            GUI.Label(new Rect(28, 55, w - 190, 28), status, state);
            if (GUI.Button(new Rect(w - 154, 22, 126, 34), ArenaLabel())) NextArena();
            if (GUI.Button(new Rect(w - 154, 57, 126, 28), showMoveLog ? "СКРЫТЬ ХОДЫ" : "ХОДЫ")) showMoveLog = !showMoveLog;
            if (showMoveLog && moveLog.Count > 0)
            {
                float panelHeight = Mathf.Min(300f, h - 250f);
                GUI.color = new Color(.025f, .035f, .055f, .96f); GUI.Box(new Rect(24, 100, w - 48, panelHeight), GUIContent.none); GUI.color = Color.white;
                logScroll = GUI.BeginScrollView(new Rect(34, 108, w - 68, panelHeight - 16), logScroll, new Rect(0, 0, w - 92, Mathf.Max(panelHeight - 24, moveLog.Count * 24f)));
                for (int i = 0; i < moveLog.Count; i++) GUI.Label(new Rect(6, i * 24, w - 110, 22), moveLog[i]);
                GUI.EndScrollView();
            }
            GUI.color = new Color(.08f, .11f, .16f, .96f); GUI.Box(new Rect(18, h - 112, w - 36, 94), GUIContent.none); GUI.color = Color.white;
            float bw = (w - 68f) / 3f, y1 = h - 103f, y2 = h - 57f;
            if (GUI.Button(new Rect(26, y1, bw, 38), "НОВАЯ")) ResetGame();
            if (GUI.Button(new Rect(34 + bw, y1, bw, 38), playAgainstAI ? "РЕЖИМ: ИИ" : "2 ИГРОКА")) { playAgainstAI = !playAgainstAI; ResetGame(); }
            if (GUI.Button(new Rect(42 + bw * 2f, y1, bw, 38), "ИИ: " + DifficultyLabel())) { aiDepth = aiDepth % 4 + 1; SaveGame(); }
            if (GUI.Button(new Rect(26, y2, bw, 38), "ОТМЕНИТЬ")) UndoMove();
            if (GUI.Button(new Rect(34 + bw, y2, bw, 38), "КОПИЯ PGN")) CopyPgn();
            if (gameOver && GUI.Button(new Rect(42 + bw * 2f, y2, bw, 38), "АНАЛИЗ")) StartCoroutine(AnalyzeGame());
            if (!gameOver && CanClaimDraw() && GUI.Button(new Rect(42 + bw * 2f, y2, bw, 38), "НИЧЬЯ")) ClaimDraw();
        }
        else
        {
            GUI.Label(new Rect(w - 470, 28, 300, 30), status, state);
            if (GUI.Button(new Rect(w - 160, 26, 140, 36), ArenaLabel())) NextArena();
            GUI.color = new Color(.08f, .11f, .16f, .94f); GUI.Box(new Rect(18, h - 78, w - 36, 60), GUIContent.none); GUI.color = Color.white;
            if (GUI.Button(new Rect(34, h - 66, 145, 38), "НОВАЯ ПАРТИЯ")) ResetGame();
            if (GUI.Button(new Rect(190, h - 66, 145, 38), playAgainstAI ? "РЕЖИМ: ИИ" : "РЕЖИМ: 2 ИГРОКА")) { playAgainstAI = !playAgainstAI; ResetGame(); }
            if (GUI.Button(new Rect(346, h - 66, 125, 38), "ИИ: " + DifficultyLabel())) { aiDepth = aiDepth % 4 + 1; SaveGame(); }
            if (GUI.Button(new Rect(482, h - 66, 110, 38), "ОТМЕНИТЬ")) UndoMove();
            if (GUI.Button(new Rect(605, h - 66, 120, 38), "КОПИЯ PGN")) CopyPgn();
            GUI.Label(new Rect(735, h - 60, 225, 28), "Выберите фигуру, затем клетку.");
            if (!gameOver && CanClaimDraw() && GUI.Button(new Rect(w - 180, h - 66, 145, 38), "ЗАЯВИТЬ НИЧЬЮ")) ClaimDraw();
            if (gameOver && GUI.Button(new Rect(w - 340, h - 66, 145, 38), "АНАЛИЗ ПАРТИИ")) StartCoroutine(AnalyzeGame());
            if (gameOver && GUI.Button(new Rect(w - 180, h - 66, 145, 38), "СЫГРАТЬ ЕЩЁ")) ResetGame();
        }
        if (moveLog.Count > 0 && w > 800 && Screen.width > Screen.height) { GUI.color = new Color(.025f, .035f, .055f, .88f); GUI.Box(new Rect(w - 190, 110, 170, h - 210), GUIContent.none); GUI.color = Color.white; logScroll = GUI.BeginScrollView(new Rect(w - 182, 118, 154, h - 226), logScroll, new Rect(0, 0, 140, moveLog.Count * 23)); for (int i = 0; i < moveLog.Count; i++) GUI.Label(new Rect(4, i * 23, 135, 22), moveLog[i]); GUI.EndScrollView(); }
        if (showAnalysis)
        {
            float panelW = Mathf.Min(w - 48f, 560f), panelH = Mathf.Min(h - 230f, 390f);
            float panelX = (w - panelW) * .5f, panelY = 108f;
            GUI.color = new Color(.018f, .026f, .043f, .98f); GUI.Box(new Rect(panelX, panelY, panelW, panelH), GUIContent.none); GUI.color = Color.white;
            GUIStyle head = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.9f, .78f, .52f) } };
            GUI.Label(new Rect(panelX + 16, panelY + 10, panelW - 60, 28), "АНАЛИЗ ПАРТИИ", head);
            if (GUI.Button(new Rect(panelX + panelW - 38, panelY + 8, 28, 26), "X")) showAnalysis = false;
            if (analysisReport == null) GUI.Label(new Rect(panelX + 16, panelY + 48, panelW - 32, 28), analysisStatus);
            else
            {
                GUI.Label(new Rect(panelX + 16, panelY + 44, panelW - 32, 26), "Точность: " + analysisReport.Accuracy.ToString("0.0") + "%   Зевки: " + analysisReport.Blunders + "   Ошибки: " + analysisReport.Mistakes + "   Неточности: " + analysisReport.Inaccuracies);
                float contentH = Mathf.Max(panelH - 90f, analysisReport.Moves.Count * 25f);
                logScroll = GUI.BeginScrollView(new Rect(panelX + 12, panelY + 74, panelW - 24, panelH - 86), logScroll, new Rect(0, 0, panelW - 48, contentH));
                for (int i = 0; i < analysisReport.Moves.Count; i++)
                {
                    ChessMoveAnalysis move = analysisReport.Moves[i];
                    GUI.Label(new Rect(4, i * 25, panelW - 60, 23), move.Ply + ". " + move.Side + "  " + move.PlayedMove + "  —  " + move.Classification + "  (" + move.CentipawnLoss + " cp)");
                }
                GUI.EndScrollView();
            }
        }
        if (promotionPending)
        {
            float px = (w - 430f) * .5f, py = (h - 150f) * .5f;
            GUI.color = new Color(.025f, .035f, .055f, .98f); GUI.Box(new Rect(px, py, 430, 150), GUIContent.none); GUI.color = Color.white;
            GUI.Label(new Rect(px + 18, py + 16, 390, 28), "ВЫБЕРИТЕ ФИГУРУ ДЛЯ ПРЕВРАЩЕНИЯ");
            if (GUI.Button(new Rect(px + 18, py + 66, 92, 48), "ФЕРЗЬ")) ChoosePromotion(PieceKind.Queen);
            if (GUI.Button(new Rect(px + 118, py + 66, 92, 48), "ЛАДЬЯ")) ChoosePromotion(PieceKind.Rook);
            if (GUI.Button(new Rect(px + 218, py + 66, 92, 48), "СЛОН")) ChoosePromotion(PieceKind.Bishop);
            if (GUI.Button(new Rect(px + 318, py + 66, 92, 48), "КОНЬ")) ChoosePromotion(PieceKind.Knight);
        }
    }

    private IEnumerator AnalyzeGame()
    {
        if (!gameOver || moveLog.Count == 0) yield break;
        showAnalysis = true; analysisReport = null; analysisStatus = "АНАЛИЗИРУЕМ ХОДЫ…"; busy = true;
        string[] history = positionHistory.ToArray();
        string[] moves = moveLog.ToArray();
        var task = Task.Run(() => ChessGameAnalyzer.Analyze(history, moves, 1));
        while (!task.IsCompleted) yield return null;
        if (task.IsFaulted) analysisStatus = "НЕ УДАЛОСЬ ПРОАНАЛИЗИРОВАТЬ: " + task.Exception.GetBaseException().Message;
        else { analysisReport = task.Result; analysisStatus = "АНАЛИЗ ЗАВЕРШЁН"; }
        busy = false;
    }

    private void ChoosePromotion(PieceKind kind)
    {
        if (!promotionPending) return;
        promotionPending = false;
        StartCoroutine(PlayMove(new ChessMove(promotionFrom, promotionTo, kind)));
    }
    private void UndoMove()
    {
        StopAllCoroutines(); busy = false; promotionPending = false; showAnalysis = false; analysisReport = null;
        int plies = playAgainstAI && moveLog.Count > 0 && moveLog[moveLog.Count - 1].StartsWith("Чёрные: ") ? 2 : 1;
        if (positionHistory.Count <= 1) return;
        for (int i = 0; i < plies && positionHistory.Count > 1; i++)
        {
            positionHistory.RemoveAt(positionHistory.Count - 1);
            if (moveLog.Count > 0) moveLog.RemoveAt(moveLog.Count - 1);
        }
        position.LoadFen(positionHistory[positionHistory.Count - 1]);
        repetition.Clear();
        foreach (string fen in positionHistory) { var snapshot = new ChessPosition(); snapshot.LoadFen(fen); string key = snapshot.RepetitionKey(); repetition[key] = repetition.TryGetValue(key, out int count) ? count + 1 : 1; }
        ClearSelection(); gameOver = false;
        for (int i = 0; i < 64; i++) { if (pieceViews[i] != null) Destroy(pieceViews[i]); pieceViews[i] = null; }
        CreatePieces(); UpdateStatus();
    }

    private string DifficultyLabel()
    {
        switch (aiDepth)
        {
            case 1: return "ЛЁГКИЙ";
            case 2: return "СРЕДНИЙ";
            case 3: return "СИЛЬНЫЙ";
            default: return "ЭКСПЕРТ";
        }
    }

    private void CopyPgn()
    {
        GUIUtility.systemCopyBuffer = ChessPgn.Format(moveLog, gameResult);
        if (!gameOver) status = "PGN СКОПИРОВАН";
    }

    private bool CanClaimDraw()
    {
        if (playAgainstAI && position.Turn != Side.White) return false;
        return position.IsDrawByFiftyMoveRule() || (repetition.TryGetValue(position.RepetitionKey(), out int count) && count >= 3);
    }

    private void ClaimDraw()
    {
        if (!CanClaimDraw() || gameOver) return;
        gameOver = true; gameResult = "1/2-1/2"; busy = false; status = "НИЧЬЯ — ПРЕТЕНЗИЯ ПРИНЯТА"; ClearSelection(); SaveGame();
    }

    private void OnApplicationPause(bool paused) { if (paused) SaveGame(); }
    private void OnApplicationQuit() { SaveGame(); }

    private const string SavePrefix = "CHESS_BATTLEFIELD_";

    private void SaveGame()
    {
        PlayerPrefs.SetString(SavePrefix + "history", string.Join("\n", positionHistory));
        PlayerPrefs.SetString(SavePrefix + "moves", string.Join("\n", moveLog));
        PlayerPrefs.SetInt(SavePrefix + "aiMode", playAgainstAI ? 1 : 0);
        PlayerPrefs.SetInt(SavePrefix + "aiDepth", aiDepth);
        PlayerPrefs.SetInt(SavePrefix + "arena", arenaIndex);
        PlayerPrefs.SetInt(SavePrefix + "gameOver", gameOver ? 1 : 0);
        PlayerPrefs.SetString(SavePrefix + "result", gameResult);
        PlayerPrefs.SetString(SavePrefix + "status", status);
        PlayerPrefs.Save();
    }

    private bool LoadSavedGame()
    {
        string key = SavePrefix + "history";
        if (!PlayerPrefs.HasKey(key)) return false;
        try
        {
            string[] savedHistory = PlayerPrefs.GetString(key, "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (savedHistory.Length == 0) return false;
            positionHistory.Clear(); positionHistory.AddRange(savedHistory);
            position.LoadFen(positionHistory[positionHistory.Count - 1]);
            moveLog.Clear();
            moveLog.AddRange(PlayerPrefs.GetString(SavePrefix + "moves", "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries));
            playAgainstAI = PlayerPrefs.GetInt(SavePrefix + "aiMode", 1) == 1;
            aiDepth = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "aiDepth", 2), 1, 4);
            arenaIndex = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "arena", 0), 0, 2);
            gameOver = PlayerPrefs.GetInt(SavePrefix + "gameOver", 0) == 1;
            gameResult = PlayerPrefs.GetString(SavePrefix + "result", "*");
            status = PlayerPrefs.GetString(SavePrefix + "status", "");
            repetition.Clear();
            foreach (string fen in positionHistory)
            {
                var snapshot = new ChessPosition(); snapshot.LoadFen(fen);
                string repetitionKey = snapshot.RepetitionKey();
                repetition[repetitionKey] = repetition.TryGetValue(repetitionKey, out int count) ? count + 1 : 1;
            }
            return true;
        }
        catch
        {
            position.SetInitial(); positionHistory.Clear(); moveLog.Clear(); repetition.Clear();
            PlayerPrefs.DeleteKey(SavePrefix + "history");
            return false;
        }
    }

    private void ResetGame()
    {
        StopAllCoroutines(); busy = false; showAnalysis = false; analysisReport = null; gameOver = false; gameResult = "*"; promotionPending = false; position.SetInitial(); ClearSelection(); moveLog.Clear(); repetition.Clear(); positionHistory.Clear();
        for (int i = 0; i < 64; i++) { if (pieceViews[i] != null) Destroy(pieceViews[i]); pieceViews[i] = null; }
        CreatePieces(); RecordPosition(); UpdateStatus(); SaveGame(); if (playAgainstAI && position.Turn == Side.Black) StartCoroutine(ComputerTurn());
    }
}

