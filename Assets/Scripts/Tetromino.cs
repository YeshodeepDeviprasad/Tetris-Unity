using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.PlayerLoop;

public class Tetromino : MonoBehaviour
{
    public enum PieceType
    {
        I,
        J,
        L,
        O,
        S,
        T,
        Z
    }

    [Header("Piece Settings")] [SerializeField]
    private PieceType pieceType;

    [SerializeField] private bool canRotate = true;


    [Header("Timing Settings")] 
    public float fallTime;
    [SerializeField] private float moveRepeatDelay = 0.15f;
    [SerializeField] private float moveRepeatRate = 0.05f;
    [SerializeField] private float softDropRepeatRate = 0.05f;

    private TetrisControls controls;
    private float heldMoveDirection;
    private bool moveHeld;
    private bool softDropHeld;
    private bool rotateRequested;
    private float fallTimer, moveTimer, softDropTimer;

    private int rotationIndex = 0;

    private static readonly Vector2Int[][] JLSTZ_CW_Kicks = new[]
    {
        new[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(1, 1),
            new Vector2Int(0, -2),
            new Vector2Int(1, -2),
            new Vector2Int(2, 0)
        },

        new[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, -1),
            new Vector2Int(0, 2),
            new Vector2Int(-1, 2),
            new Vector2Int(-2, 0)
        },

        new[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, -2),
            new Vector2Int(-1, -2),
            new Vector2Int(-2, 0)
        },

        new[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 2),
            new Vector2Int(2, 0)
        }



    };

    private static readonly Vector2Int[][] J_CW_Kicks = new[]
    {
        new[]
        {
            new Vector2Int(0,0),
            new Vector2Int(-1,0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, -2),
            new Vector2Int(-1, -2),
            new Vector2Int(-2, 0)
        },
        
        new[]
        {
            new Vector2Int(0,0),
            new Vector2Int(1,0),
            new Vector2Int(1, -1),
            new Vector2Int(0, 2),
            new Vector2Int(1, 2),
            new Vector2Int(2, 0)
        },
        
        new[]
        {
            new Vector2Int(0,0),
            new Vector2Int(1,0),
            new Vector2Int(1, 1),
            new Vector2Int(0, -2),
            new Vector2Int(1, -2),
            new Vector2Int(2, 0)
        },
        
        new[]
        {
            new Vector2Int(0,0),
            new Vector2Int(-1,0),
            new Vector2Int(-1, -1),
            new Vector2Int(0, 2),
            new Vector2Int(-1, 2),
            new Vector2Int(-2, 0)
        }
        
        
    };

    private static readonly Vector2Int[] I_CW_Kicks_0to1 = new[]
    {
        
            new Vector2Int(0,0),
            new Vector2Int(-2,0),
            new Vector2Int(-3, 0),
            new Vector2Int(1, 0),
            new Vector2Int(-2, -1),
            new Vector2Int(1, 2)
        
    };
    
    private static readonly Vector2Int[] I_CW_Kicks_1to0 = new[]
    {
        
            new Vector2Int(0,0),
            new Vector2Int(2,0),
            new Vector2Int(-2, 0),
            new Vector2Int(2, 1),
            new Vector2Int(-2, -2)
        
    };

    private void Awake()
    {
        controls = new TetrisControls();
    }

    private void OnEnable()
    {
        var g = controls.Gameplay;
        g.Move.performed += OnMove;
        g.Move.canceled += ctx => moveHeld = false;
        g.SoftDrop.performed += OnSoftDrop;
        g.SoftDrop.canceled += ctx => softDropHeld = false;
        g.Rotate.performed += ctx =>
        {
            if (canRotate && GameManager.Instance.IsGameRunning && !GameManager.Instance.IsPaused)
                rotateRequested = true;
        };
        g.Pause.performed += ctx => GameManager.Instance.TogglePause();
        g.Enable();
        fallTime = GameManager.Instance.CurrentFallTime;

    }

    private void OnDisable()
    {
        var g = controls.Gameplay;
        g.Move.performed -= OnMove;
        g.Move.canceled -= ctx => moveHeld = false;
        g.SoftDrop.performed -= OnSoftDrop;
        g.SoftDrop.canceled -= ctx => softDropHeld = false;
        g.Rotate.performed -= null;
        g.Pause.performed -= null;
        g.Disable();
    }

    private void OnMove(InputAction.CallbackContext ctx)
    {
        if (!GameManager.Instance.IsGameRunning || GameManager.Instance.IsPaused) return;
        var v = ctx.ReadValue<Vector2>();
        heldMoveDirection = Mathf.Sign(v.x);
        moveHeld = heldMoveDirection != 0f;
        AttemptHorizontalMove(heldMoveDirection);
        moveTimer = 0f;
    }

    private void OnSoftDrop(InputAction.CallbackContext ctx)
    {
        if (!GameManager.Instance.IsGameRunning || GameManager.Instance.IsPaused) return;
        softDropHeld = true;
        AttemptSoftDrop();
        softDropTimer = 0f;
    }

    private void Update()
    {
        if (!GameManager.Instance.IsGameRunning || GameManager.Instance.IsPaused) return;

        if (moveHeld && (moveTimer += Time.deltaTime) >= moveRepeatDelay)
        {
            AttemptHorizontalMove(heldMoveDirection);
            moveTimer -= moveRepeatRate;
        }

        if (softDropHeld && (softDropTimer += Time.deltaTime) >= softDropRepeatRate)
        {
            AttemptSoftDrop();
            softDropTimer -= softDropRepeatRate;
        }

        if (rotateRequested)
        {
            AttemptRotateCW();
            rotateRequested = false;
        }

        HandleGravityAndLock();
    }

    private void HandleGravityAndLock()
    {
        fallTimer += Time.deltaTime;
        if (fallTimer < fallTime) return;
        fallTimer = 0f;

        var prev = transform.position;
        transform.position += Vector3.down;
        if (!IsValidPosition())
        {
            transform.position = prev;
            if(IsAnyBlockAboveGrid()) {GameManager.Instance.GameOver();
                return;
            }

            if (IsCompletelyWithinGrid())
            {
                AddToGrid();
                GameManager.Instance.PlayBlockPlaced();
                GameManager.Instance.AddPlacementScore();
                var fullRows = TetrisGrid.Instance.GetFullRows();
                enabled = false;
                if (fullRows.Count > 0) StartCoroutine(FlashAndClear(fullRows));
                else FinishLockCycle(0);
            }
        }
    }

    private Vector2 GetLocalPivot(PieceType t)
    {
        return Vector2.zero;
    }

    private void AttemptRotateCW()
    {
        var oldRot = transform.rotation;
        var oldPos = transform.position;
    
        Vector2 localPivot = GetLocalPivot(pieceType);
        Vector3 worldPivot = transform.TransformPoint(localPivot);
    
        int fromState = rotationIndex;
        int toState;
        Vector2Int[] kicks;
        float angle;
    
        if (pieceType == PieceType.I)
        {
            toState = fromState ^ 1;
            kicks = (fromState == 0) ? I_CW_Kicks_0to1 : I_CW_Kicks_1to0;
            angle = (fromState == 0) ? -90f : 90f;
        }
        else if (pieceType == PieceType.S || pieceType == PieceType.Z)
        {
            toState = (fromState + 1) % 2;
            kicks = (fromState == 0) ? JLSTZ_CW_Kicks[0] : JLSTZ_CW_Kicks[3];
            angle = (fromState == 0) ? -90f : 90f;
        } else if (pieceType == PieceType.J)
        {
            toState = (fromState + 1) & 3;
            kicks = J_CW_Kicks[fromState];
            angle = -90f;
        }
        else
        {
            toState = (fromState + 1) & 3;
            kicks = JLSTZ_CW_Kicks[fromState];
            angle = -90f;
        }
        Debug.Log($"AttemptRotateCW: piece ={pieceType}, from = {fromState }, to = {toState}, pivot = {worldPivot}");
        transform.RotateAround(worldPivot, Vector3.forward, angle);
        Debug.Log($"Rotated plugin: now trying {kicks.Length} kicks for piece = {pieceType}");
        var rotatedPos = transform.position;
        foreach (var k in kicks)
        {
            transform.position = rotatedPos + new Vector3(k.x, k.y, 0f);
            var reason = GetInvalidReasonWithBlockInfo();
            if (reason == null)
            {
                rotationIndex = toState;
                Debug.Log($"Rotation succeeded with kick {k}.");
                GameManager.Instance.PlayRotateBlock();
                return;
            }
            Debug.LogWarning($"Kick {k}: testpos={transform.position} - failed because {reason}");
        }
        Debug.LogError($"Rotation failed for piece {pieceType} from state {fromState} to {toState}. Reverting. ");
        GameManager.Instance.PlayNegativeBeep();
        transform.rotation = oldRot;
        transform.position = oldPos;
    }
    
    
    private IEnumerator FlashAndClear(List<int> rows)
    {
        GameManager.Instance.PlayLineCleared();
        const int flashes = 6;
        const float interval = 0.2f;
        int w = TetrisGrid.Instance.width;
        var blocks = new List<Transform>();
        foreach (int y in rows)
        {
            for (int x = 0; x < w; x++)
            {
                if(TetrisGrid.Instance.grid[x,y] != null) blocks.Add(TetrisGrid.Instance.grid[x,y]);
            }
        }

        for (int i = 0; i < flashes; i++)
        {
            bool show = (i % 2) == 1;
            foreach (var t in blocks)
            {
                if(t!=null) t.gameObject.SetActive(show);
            }

            yield return new WaitForSeconds(interval);
        }

        foreach (var t in blocks)
        {
            if(t!=null) t.gameObject.SetActive(true);
        }

        int cleared = TetrisGrid.Instance.ClearFullLines();
        FinishLockCycle(cleared);
    }

    private void FinishLockCycle(int clearedLines)
    {
        GameManager.Instance.AddClearedLines(clearedLines);
        FindFirstObjectByType<TetrominoSpawner>().SpawnNewTetroMino();
    }

    private bool IsAnyBlockAboveGrid()
    {
        foreach (Transform b in transform)
        {
            if (Mathf.RoundToInt(b.position.y) >= TetrisGrid.Instance.height) return true;
        }

        return false;
    }

    private void AttemptHorizontalMove(float dir)
    {
        var prev = transform.position;
        transform.position += new Vector3(dir, 0, 0);
        if (!IsValidPosition()) transform.position = prev;
    }

    private void AttemptSoftDrop()
    {
        var prev = transform.position;
        transform.position += Vector3.down;
        if (!IsValidPosition()) transform.position = prev;
    }

    private bool IsValidPosition()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            var b = transform.GetChild(i);
            Vector2 p = Round(b.position);
            int x = (int)p.x, y = (int)p.y;
            if (x < 0 || x >= TetrisGrid.Instance.width) return false;
            if (y < 0) return false;
            if (y < TetrisGrid.Instance.height && TetrisGrid.Instance.grid[x, y] != null) return false;
        }

        return true;
    }

    private bool IsCompletelyWithinGrid()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            var b = transform.GetChild(i);
            Vector2 p = Round(b.position);
            int x = (int)p.x, y = (int)p.y;
            
            if (x < 0 || x >= TetrisGrid.Instance.width || y < 0 || y >= TetrisGrid.Instance.height) return false;
        }

        return true;
    }

    private Vector2 Round(Vector3 v) => new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));

    private void AddToGrid()
    {

        foreach (Transform b in transform)
        {
            Vector2 p = Round(b.position);
            int x = (int)p.x, y = (int)p.y;
            if (x >= 0 && x < TetrisGrid.Instance.width && y >= 0 && y < TetrisGrid.Instance.height)
                TetrisGrid.Instance.grid[x, y] = b;
        }
    }

    private string GetInvalidReasonWithBlockInfo()
    {
        int w = TetrisGrid.Instance.width;
        int h = TetrisGrid.Instance.height;
    
        for (int i = 0; i < transform.childCount; i++)
        {
            var b = transform.GetChild(i);
            Vector2 p = Round(b.position);
            int x = (int)p.x, y = (int)p.y;
            
            if (x < 0 || x >= w) return $"block#{i} at ({x}, {y}) outside X=[0...{w - 1}]";
            
            if (y < 0) return $"block#{i} at ({x}, {y}) below Y = 0";
    
            if (y >= h) return $"block#{i} at ({x}, {y}) >= height({h})";
    
            if (TetrisGrid.Instance.grid[x, y] != null) return $"block#{i} at ({x}, {y}) collides with existing";
        }
    
        return null;
    }
    
    
    
    
}
