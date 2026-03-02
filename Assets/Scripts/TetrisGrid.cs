using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class TetrisGrid : MonoBehaviour
{
    public static TetrisGrid Instance { get; private set; }

    public int width = 10;

    public int height = 20;

    public Transform[,] grid;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if(Instance!= null && Instance != this) Destroy(gameObject);
        Instance = this;
        grid = new Transform[width, height];
    }

    public List<int> GetFullRows()
    {
        var rows = new List<int>();
        for (int y = 0; y < height; y++)
        {
            if (IsRowFull(y))
                rows.Add(y);
            
        }

        return rows;
    }

    public bool IsRowFull(int y)
    {
        for (int x = 0; x < width; x++)
        {
            if (grid[x, y] == null) return false;
        }

        return true;
    }

    public void ClearRow(int y)
    {
        for (int x = 0; x < width; x++)
        {
            Destroy(grid[x,y].gameObject);
            grid[x, y] = null;
        }
    }

    public void MoveRowDown(int y, int amount)
    {
        for (int x = 0; x < width; x++)
        {
            Transform t = grid[x, y];
            if (t != null)
            {
                grid[x, y] = null;
                grid[x, y - amount] = t;
                t.position += Vector3.down * amount;
            }
        }
    }

    public int ClearFullLines()
    {
        int cleared = 0;
        for (int y = 0; y < height; y++)
        {
            if (IsRowFull(y))
            {
                ClearRow(y);
                cleared++;
                
            } else if (cleared>0)
            {
                MoveRowDown(y,cleared);
            }
        }

        return cleared;
    }
    

    // Update is called once per frame
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.grey;
        Vector3 origin = transform.position + new Vector3(-0.5f, -0.5f, 0f);

        for (int x = 0; x <= width; x++)
        {
            Vector3 start = origin + new Vector3(x, 0, 0);
            Vector3 end = origin + new Vector3(x, height, 0);
            Gizmos.DrawLine(start,end);
        }
        
        for (int y = 0; y <= height; y++)
        {
            Vector3 start = origin + new Vector3(0, y, 0);
            Vector3 end = origin + new Vector3(width, y, 0);
            Gizmos.DrawLine(start,end);
        }
    }
}
