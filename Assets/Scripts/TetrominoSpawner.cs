using UnityEngine;

public class TetrominoSpawner : MonoBehaviour
{
    [Header("In Game Spawner")] public GameObject [] tetrominoPrefabs;

    public Transform previewSpawnPoint;

    private int nextIndex;
    private GameObject currentPreview;

    void Start()
    {
        nextIndex = Random.Range(0, tetrominoPrefabs.Length);
        
    }

    public void SpawnNewTetroMino()
    {
        Vector3 spawnPos = new Vector3(5, 19, 0);

        GameObject go = Instantiate(tetrominoPrefabs[nextIndex], spawnPos, Quaternion.identity);
        
        var tet = go.GetComponent<Tetromino>();

        tet.fallTime = GameManager.Instance.CurrentFallTime;

        nextIndex = Random.Range(0, tetrominoPrefabs.Length);
        
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (currentPreview != null) Destroy(currentPreview);

        currentPreview = Instantiate(tetrominoPrefabs[nextIndex], previewSpawnPoint.position, Quaternion.identity);
        var tScript = currentPreview.GetComponent<Tetromino>();
        if (tScript != null) tScript.enabled = false;
        
        
    }

    public void ClearPreview()
    {
        if (currentPreview != null)
        {
            Destroy(currentPreview);
        } 
    }
}
