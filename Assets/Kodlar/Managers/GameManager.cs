
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Random = UnityEngine.Random;

public class GameManager : MonoBehaviour
{
    [Header("Spawn")]
    public float spawnY = -5.2f;
    public float spawnZ = -1f;
    public float[] spawnX = { -3f, 0f, 3f };

    [Header("Game Over")]
    public GameObject gameOverPanel;

    [Header("References")]
    public Board board;

    private readonly List<Block> currentBlocks = new List<Block>();

    private bool spawningNewBlocks;
    private bool gameOver;
    private bool scoreSubmissionStarted;

    private int ShapeCount => Block.ShapeCount;

    private const string SUBMIT_SCORE_SCRIPT = "SubmitLeaderboardScore";
    private const float SCORE_SUBMISSION_DELAY = 0.85f;
    private const float AUTH_WAIT_TIMEOUT = 15f;

    private const string SAVED_SHAPES_KEY = "BLOKLARI_CORTLAT_SAVED_SHAPES";
    private const string SAVED_GAME_ACTIVE_KEY = "BLOKLARI_CORTLAT_GAME_ACTIVE";

    private readonly Queue<int> recentShapes = new Queue<int>();
    private readonly Queue<string> recentSets = new Queue<string>();

    private const int RECENT_SHAPE_MEMORY = 7;
    private const int RECENT_SET_MEMORY = 10;

    [Serializable]
    private class SavedShapeData
    {
        public List<int> shapeIndexes = new List<int>();
    }

    private void Awake()
    {
        if (board == null)
            board = FindFirstObjectByType<Board>();

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void Start()
    {
        if (board == null)
            board = FindFirstObjectByType<Board>();

        FindExistingBlocks();

        if (currentBlocks.Count == 0)
        {
            if (!TryRestoreSavedBlocks())
                SpawnNewBlocks();
        }
        else
        {
            PositionBlocksInSlots();
            SaveCurrentBlocks();
            CheckGameOverState();
        }
    }

    private void FindExistingBlocks()
    {
        currentBlocks.Clear();

        Block[] blocks = FindObjectsByType<Block>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);

        foreach (Block block in blocks)
        {
            if (block == null || block.IsPlaced())
                continue;

            if (!currentBlocks.Contains(block))
                currentBlocks.Add(block);
        }

        currentBlocks.Sort((a, b) =>
            a.transform.position.x.CompareTo(b.transform.position.x));

        while (currentBlocks.Count > 3)
            currentBlocks.RemoveAt(currentBlocks.Count - 1);
    }

    private bool TryRestoreSavedBlocks()
    {
        if (PlayerPrefs.GetInt(SAVED_GAME_ACTIVE_KEY, 0) != 1)
            return false;

        string json = PlayerPrefs.GetString(SAVED_SHAPES_KEY, "");

        if (string.IsNullOrEmpty(json))
            return false;

        try
        {
            SavedShapeData data = JsonUtility.FromJson<SavedShapeData>(json);

            if (data == null || data.shapeIndexes == null ||
                data.shapeIndexes.Count == 0)
                return false;

            currentBlocks.Clear();

            int count = Mathf.Min(3, data.shapeIndexes.Count);

            for (int i = 0; i < count; i++)
            {
                int shapeIndex = Mathf.Clamp(
                    data.shapeIndexes[i],
                    0,
                    ShapeCount - 1);

                Block restoredBlock = CreateRuntimeBlock(shapeIndex);

                if (restoredBlock != null)
                    currentBlocks.Add(restoredBlock);
            }

            if (currentBlocks.Count == 0)
                return false;

            PositionBlocksInSlots();
            SaveCurrentBlocks();

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Kayýtlý bloklar yüklenemedi: " + exception);
            return false;
        }
    }

    private void SaveCurrentBlocks()
    {
        SavedShapeData data = new SavedShapeData();

        for (int i = 0; i < currentBlocks.Count; i++)
        {
            Block block = currentBlocks[i];

            if (block == null || block.IsPlaced())
                continue;

            data.shapeIndexes.Add(
                Mathf.Clamp(block.shapeType, 0, ShapeCount - 1));
        }

        if (data.shapeIndexes.Count == 0)
        {
            PlayerPrefs.DeleteKey(SAVED_SHAPES_KEY);
            PlayerPrefs.Save();
            return;
        }

        PlayerPrefs.SetString(
            SAVED_SHAPES_KEY,
            JsonUtility.ToJson(data));

        PlayerPrefs.SetInt(SAVED_GAME_ACTIVE_KEY, 1);
        PlayerPrefs.Save();
    }

    private void ClearSavedGame()
    {
        PlayerPrefs.DeleteKey(SAVED_SHAPES_KEY);
        PlayerPrefs.SetInt(SAVED_GAME_ACTIVE_KEY, 0);
        PlayerPrefs.Save();
    }

    public void BlockPlaced(Block block)
    {
        if (gameOver)
            return;

        if (block != null)
            currentBlocks.Remove(block);

        SaveCurrentBlocks();

        if (currentBlocks.Count > 0)
        {
            CheckGameOverState();

            if (gameOver)
                return;
        }

        if (currentBlocks.Count == 0)
            SpawnNewBlocks();
    }

    private void SpawnNewBlocks()
    {
        if (spawningNewBlocks || gameOver)
            return;

        spawningNewBlocks = true;

        ClearOldUnplacedBlocks();

        List<int> selectedShapes = GenerateSafeThreeFast();

        if (selectedShapes == null || selectedShapes.Count < 3)
            selectedShapes = GenerateFallbackThree();

        currentBlocks.Clear();

        for (int i = 0; i < 3; i++)
        {
            int shapeIndex = selectedShapes[i];
            Block newBlock = CreateRuntimeBlock(shapeIndex);

            if (newBlock != null)
            {
                currentBlocks.Add(newBlock);
                RememberShape(shapeIndex);
            }
        }

        RememberSet(selectedShapes);
        PositionBlocksInSlots();

        SaveCurrentBlocks();

        spawningNewBlocks = false;

        CheckGameOverState();
    }

    private void ClearOldUnplacedBlocks()
    {
        Block[] blocks = FindObjectsByType<Block>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);

        foreach (Block block in blocks)
        {
            if (block == null || block.IsPlaced() ||
                currentBlocks.Contains(block))
                continue;

            Destroy(block.gameObject);
        }
    }

    private Block CreateRuntimeBlock(int shapeIndex)
    {
        if (ShapeCount <= 0)
        {
            Debug.LogError("Block.cs içinde geçerli þekil bulunamadý.");
            return null;
        }

        GameObject blockObject = new GameObject("Block_Runtime");
        Block newBlock = blockObject.AddComponent<Block>();

        newBlock.shapeType = Mathf.Clamp(
            shapeIndex,
            0,
            ShapeCount - 1);

        CopyFaceSettings(newBlock);

        blockObject.transform.position =
            new Vector3(0f, spawnY, spawnZ);

        return newBlock;
    }

    private void CopyFaceSettings(Block target)
    {
        Block template = FindFaceTemplate();

        if (template == null || target == null)
            return;

        target.normalFace = template.normalFace;
        target.holdingFace = template.holdingFace;
        target.placedFace = template.placedFace;
        target.adjacentFace = template.adjacentFace;

        target.normalFaces = template.normalFaces != null
            ? (Sprite[])template.normalFaces.Clone()
            : null;

        target.holdingFaces = template.holdingFaces != null
            ? (Sprite[])template.holdingFaces.Clone()
            : null;

        target.placedFaces = template.placedFaces != null
            ? (Sprite[])template.placedFaces.Clone()
            : null;

        target.adjacentFaces = template.adjacentFaces != null
            ? (Sprite[])template.adjacentFaces.Clone()
            : null;

        target.faceScale = template.faceScale;
        target.faceSortingOrder = template.faceSortingOrder;
        target.diagonalCountsAsAdjacent =
            template.diagonalCountsAsAdjacent;
    }

    private Block FindFaceTemplate()
    {
        Block[] blocks = FindObjectsByType<Block>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (Block block in blocks)
        {
            if (block == null)
                continue;

            if (block.normalFace != null ||
                block.holdingFace != null ||
                block.placedFace != null ||
                block.adjacentFace != null ||
                HasAnyFace(block.normalFaces) ||
                HasAnyFace(block.holdingFaces) ||
                HasAnyFace(block.placedFaces) ||
                HasAnyFace(block.adjacentFaces))
            {
                return block;
            }
        }

        return null;
    }

    private bool HasAnyFace(Sprite[] faces)
    {
        if (faces == null)
            return false;

        for (int i = 0; i < faces.Length; i++)
        {
            if (faces[i] != null)
                return true;
        }

        return false;
    }

    private void PositionBlocksInSlots()
    {
        for (int i = 0; i < currentBlocks.Count && i < 3; i++)
        {
            Block block = currentBlocks[i];

            if (block == null)
                continue;

            block.transform.position =
                new Vector3(spawnX[i], spawnY, spawnZ);
        }
    }

    private List<int> GenerateSafeThreeFast()
    {
        if (board == null)
            return GenerateFallbackThree();

        List<int> playable = GetPlayableShapes();

        if (playable.Count == 0)
            return GenerateFallbackThree();

        List<int> candidates = new List<int>(playable);
        bool boardCrowded = IsBoardCrowded();
        List<int> result = new List<int>(3);

        for (int slot = 0; slot < 3; slot++)
        {
            int selected = ChooseBestCandidate(
                candidates,
                result,
                boardCrowded);

            if (selected < 0)
                selected = candidates[Random.Range(0, candidates.Count)];

            result.Add(selected);
        }

        if (playable.Contains(5) && Random.value < 0.30f)
        {
            if (!result.Contains(5))
            {
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    List<int> test = new List<int>(result);
                    int replaceSlot = Random.Range(0, 3);

                    test[replaceSlot] = 5;

                    if (!IsRecentSet(test))
                    {
                        result = test;
                        break;
                    }
                }
            }
        }

        if (IsRecentSet(result))
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int replaceSlot = Random.Range(0, 3);
                int replacement =
                    candidates[Random.Range(0, candidates.Count)];

                List<int> test = new List<int>(result);
                test[replaceSlot] = replacement;

                if (!IsRecentSet(test))
                {
                    result = test;
                    break;
                }
            }
        }

        return result;
    }

    private List<int> GetPlayableShapes()
    {
        List<int> playable = new List<int>();

        if (board == null)
            return playable;

        for (int i = 0; i < ShapeCount; i++)
        {
            Vector2Int[] cells = Block.GetShapeCellsForIndex(i);

            if (cells != null && board.HasAnyPlacement(cells))
                playable.Add(i);
        }

        return playable;
    }

    private int ChooseBestCandidate(
        List<int> candidates,
        List<int> alreadySelected,
        bool boardCrowded)
    {
        if (candidates.Count == 0)
            return -1;

        int bestShape = -1;
        int bestScore = int.MinValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            int shape = candidates[i];

            if (alreadySelected.Contains(shape))
                continue;

            int cellCount = GetShapeCellCount(shape);
            int score = Random.Range(0, 25);

            if (recentShapes.Contains(shape))
                score -= 90;

            foreach (int oldShape in alreadySelected)
            {
                int oldCount = GetShapeCellCount(oldShape);

                if (cellCount == oldCount)
                    score -= cellCount >= 6 ? 100 : 45;
                else
                    score += 20;

                if (cellCount >= 6 && oldCount >= 6)
                    score -= 120;
            }

            if (boardCrowded)
            {
                if (cellCount <= 2)
                    score += 65;
                else if (cellCount <= 4)
                    score += 30;
                else
                    score -= 15;
            }
            else
            {
                if (cellCount >= 6)
                    score -= 5;
                else if (cellCount >= 4)
                    score += 15;
                else
                    score += 10;
            }

            if (shape == 5)
                score += 25;

            if (score > bestScore)
            {
                bestScore = score;
                bestShape = shape;
            }
        }

        return bestShape;
    }

    private List<int> GenerateFallbackThree()
    {
        List<int> playable = GetPlayableShapes();

        if (playable.Count == 0)
            return new List<int> { 0, 1, 2 };

        Shuffle(playable);

        List<int> result = new List<int>(3);

        for (int i = 0; i < playable.Count && result.Count < 3; i++)
            result.Add(playable[i]);

        while (result.Count < 3)
            result.Add(playable[Random.Range(0, playable.Count)]);

        return result;
    }

    private void RememberShape(int shape)
    {
        recentShapes.Enqueue(shape);

        while (recentShapes.Count > RECENT_SHAPE_MEMORY)
            recentShapes.Dequeue();
    }

    private void RememberSet(List<int> set)
    {
        if (set == null || set.Count < 3)
            return;

        recentSets.Enqueue(CreateSetKey(set));

        while (recentSets.Count > RECENT_SET_MEMORY)
            recentSets.Dequeue();
    }

    private bool IsRecentSet(List<int> set)
    {
        if (set == null || set.Count < 3)
            return false;

        return recentSets.Contains(CreateSetKey(set));
    }

    private string CreateSetKey(List<int> set)
    {
        List<int> sorted = new List<int>(set);
        sorted.Sort();

        return sorted[0] + "_" + sorted[1] + "_" + sorted[2];
    }

    private bool IsBoardCrowded()
    {
        if (board == null)
            return false;

        bool[,] state = board.GetBoardStateCopy();

        if (state == null)
            return false;

        int occupied = 0;
        int total = 0;

        for (int x = 0; x < state.GetLength(0); x++)
        {
            for (int y = 0; y < state.GetLength(1); y++)
            {
                total++;

                if (state[x, y])
                    occupied++;
            }
        }

        return total > 0 && (float)occupied / total >= 0.55f;
    }

    private int GetShapeCellCount(int shapeIndex)
    {
        Vector2Int[] cells = Block.GetShapeCellsForIndex(shapeIndex);

        return cells != null ? cells.Length : 1;
    }

    private void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            int temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    private void CheckGameOverState()
    {
        if (gameOver || board == null || currentBlocks.Count == 0)
            return;

        foreach (Block block in currentBlocks)
        {
            if (block == null || block.IsPlaced())
                continue;

            int shapeIndex = Mathf.Clamp(
                block.shapeType,
                0,
                ShapeCount - 1);

            Vector2Int[] cells =
                Block.GetShapeCellsForIndex(shapeIndex);

            if (cells != null && board.HasAnyPlacement(cells))
                return;
        }

        TriggerGameOver();
    }

    private void TriggerGameOver()
    {
        if (gameOver)
            return;

        gameOver = true;
        ClearSavedGame();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        else
        {
            Debug.LogError(
                "Game Over Panel atanmadý! GameManager Inspector bölümünden paneli baðla.");
        }

        AudioManager audioManager = FindFirstObjectByType<AudioManager>();

        if (audioManager != null)
            audioManager.PlayGameOver();

        int finalScore = board != null ? board.score : 0;

        if (!scoreSubmissionStarted)
        {
            scoreSubmissionStarted = true;
            StartCoroutine(SubmitFinalScoreAfterDelay(finalScore));
        }
    }

    private IEnumerator SubmitFinalScoreAfterDelay(int finalScore)
    {
        yield return new WaitForSecondsRealtime(SCORE_SUBMISSION_DELAY);

        float waited = 0f;
        bool ready = false;

        while (waited < AUTH_WAIT_TIMEOUT)
        {
            bool servicesReady =
                UnityServices.State == ServicesInitializationState.Initialized;

            bool signedIn = false;

            try
            {
                signedIn = AuthenticationService.Instance != null &&
                           AuthenticationService.Instance.IsSignedIn;
            }
            catch
            {
                signedIn = false;
            }

            bool profileReady =
                PlayerAuthentication.Instance == null ||
                PlayerAuthentication.Instance.IsReady;

            if (servicesReady && signedIn && profileReady)
            {
                ready = true;
                break;
            }

            yield return new WaitForSecondsRealtime(0.25f);
            waited += 0.25f;
        }

        if (!ready)
        {
            Debug.LogWarning(
                "Skor gönderilmedi: Oyuncu giriþi hazýr deðil. " +
                "Oyun sonu ekraný açýlmaya devam eder.");

            yield break;
        }

        Debug.Log("Liderlik tablosuna gönderilecek son skor: " + finalScore);

        SubmitFinalScoreAsync(finalScore);
    }

    private async void SubmitFinalScoreAsync(int finalScore)
    {
        try
        {
            Dictionary<string, object> arguments =
                new Dictionary<string, object>
                {
                    { "score", finalScore }
                };

            string response =
                await CloudCodeService.Instance.CallEndpointAsync(
                    SUBMIT_SCORE_SCRIPT,
                    arguments);

            Debug.Log(
                "Liderlik tablosu skor gönderme cevabý: " + response);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Liderlik tablosuna skor gönderilirken hata oluþtu: " +
                exception);
        }
    }

    public void ReplayGame()
    {
        ClearSavedGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void RecordBeforePlacement(Block block)
    {
        SaveCurrentBlocks();
    }

    public void RegisterLineClear()
    {
        SaveCurrentBlocks();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveCurrentBlocks();
    }

    private void OnApplicationQuit()
    {
        SaveCurrentBlocks();
    }
}
