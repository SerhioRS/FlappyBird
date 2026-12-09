using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class Controller : MonoBehaviour
{
    private GameEvents _events;
    private float _horizontal;

    public void Initialize(GameEvents events)
    {
        Unsubscribe();
        _events = events;
        _events.GameStarted += OnGameStarted;
        PublishInput();
    }

    private void Update()
    {
        if (_events == null) return;

        PublishInput();
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            _events.RequestStart();
    }

    private void OnGameStarted() => PublishInput();

    private void PublishInput()
    {
        Keyboard keyboard = Keyboard.current;
        float horizontal = 0f;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
        }

        if (Mathf.Approximately(horizontal, _horizontal)) return;
        _horizontal = horizontal;
        _events?.PublishPlayerMove(horizontal);
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (_events == null) return;
        _events.GameStarted -= OnGameStarted;
    }
}
