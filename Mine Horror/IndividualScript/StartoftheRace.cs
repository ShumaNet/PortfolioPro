using System;
using UnityEngine;


public class StartoftheRace : MonoBehaviour
{
    public Func<bool> StartingRace;
    [SerializeField] RunnerCamera _camera;

    private bool IsGameStarted = false;

    void Update()
    {
        CheckForStartInput();
    }

    void CheckForStartInput()
    {
        if (IsGameStarted)
            return;

        bool tapped = false;

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            tapped = true;
        }

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                tapped = true;
            }
        }

        if (tapped)
        {
            GameStart();
        }
    }

    public void GameStart()
    {
        if (IsGameStarted) return;

        IsGameStarted = true;
        Debug.Log("СТАРТ НАЖАТ!");

        // Напрямую без событий
        RunnerCamera cam = FindObjectOfType<RunnerCamera>();
        if (cam != null)
        {
            Debug.Log("КАМЕРА НАЙДЕНА, ВЫЗЫВАЮ СТАРТ");
            cam.StartGame();
            StartingRace?.Invoke();
        }
        else
        {
            Debug.LogError("КАМЕРА НЕ НАЙДЕНА!");
        }
    }
}   
    

