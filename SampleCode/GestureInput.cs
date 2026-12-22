using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class GestureInput : MonoBehaviour
{
    public event Action<GameAction> OnAction;
    public event Action<string> OnHint;

    private enum SwipeDirection { None, Right, Left, Up, Down }
    private enum SwipePhase { Idle, Swiping, Chaining }

    [Header("Gesture Settings")]
    [SerializeField] private float holdDelay = 0.3f;
    [SerializeField] private float doubleTapWindow = 0.32f;
    [SerializeField] private float pendingSwipeTimeout = 0.7f;
    [SerializeField] private float reverseSwipeWindow = 0.65f;

    public bool CircleArmed { get; set; }

    private bool inputEnabled = true;
    public bool InputEnabled
    {
        get => inputEnabled;
        set
        {
            inputEnabled = value;
            if (!value)
            {
                isPointerActive = false;
                isKeyboardGuarding = false;
                pendingDirection = SwipeDirection.None;
            }
        }
    }

    public bool Holding => (isPointerActive && holdTriggered && phase == SwipePhase.Idle) || isKeyboardGuarding;

    private float SwipeThreshold =>
        Mathf.Max(22f, Mathf.Min(Screen.width, Screen.height) * 0.045f) * GameSettings.SwipeScale;

    private bool isPointerActive;
    private bool isChaining;
    private bool isDrawingCurve;
    private bool holdTriggered;
    private bool isKeyboardGuarding;

    private SwipePhase phase = SwipePhase.Idle;
    private SwipeDirection currentDirection = SwipeDirection.None;
    private SwipeDirection pullbackDirection = SwipeDirection.None;
    private SwipeDirection pendingDirection = SwipeDirection.None;

    private Vector2 swipeStart;
    private Vector2 chainAnchor;
    private Vector2 peakPosition;
    private Vector2 lastTapPosition;

    private float maxProjection;
    private float peakDeltaX;
    private float pressStartTime;
    private float pendingSwipeTime;
    private float lastTapTime = -10f;
    private int fallbackJumpSide;

    private readonly List<Vector2> gesturePath = new List<Vector2>();

    private void Update()
    {
        if (!inputEnabled) return;

        HandleKeyboardInput();
        HandlePointerInput();

        if (isPointerActive && phase == SwipePhase.Idle && !holdTriggered &&
            Time.unscaledTime - pressStartTime > holdDelay)
        {
            holdTriggered = true;
            lastTapTime = -10f;
            TriggerAction(GameAction.Guard);
        }

        if (pendingDirection != SwipeDirection.None &&
            Time.unscaledTime - pendingSwipeTime > pendingSwipeTimeout)
        {
            pendingDirection = SwipeDirection.None;
            OnHint?.Invoke("Tek yön yetmez, hemen geri çek!");
        }
    }

    private void HandleKeyboardInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool rightPressed = keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame;
        bool leftPressed = keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame;
        bool upPressed = keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame;

        if (upPressed)
        {
            bool holdingRight = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool holdingLeft = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;

            if (holdingRight && !holdingLeft) TriggerAction(GameAction.JumpRight);
            else if (holdingLeft && !holdingRight) TriggerAction(GameAction.JumpLeft);
            else TriggerAction(GameAction.Jump);
        }
        else
        {
            if (rightPressed) TriggerAction(GameAction.Right);
            if (leftPressed) TriggerAction(GameAction.Left);
        }

        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            TriggerAction(GameAction.Crouch);

        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame)
            TriggerAction(GameAction.Attack);

        if (keyboard.eKey.wasPressedThisFrame && CircleArmed)
            TriggerAction(GameAction.Special);

        if (keyboard.gKey.wasPressedThisFrame || keyboard.leftShiftKey.wasPressedThisFrame)
        {
            isKeyboardGuarding = true;
            TriggerAction(GameAction.Guard);
        }

        if (!keyboard.gKey.isPressed && !keyboard.leftShiftKey.isPressed)
            isKeyboardGuarding = false;
    }

    private void HandlePointerInput()
    {
        var pointer = Pointer.current;
        if (pointer == null) return;

        Vector2 position = pointer.position.ReadValue();

        if (pointer.press.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            HandlePointerDown(position);
        }
        else if (pointer.press.isPressed && isPointerActive)
        {
            HandlePointerMove(position);
        }

        if (pointer.press.wasReleasedThisFrame)
            HandlePointerUp();
    }

    private void HandlePointerDown(Vector2 position)
    {
        isPointerActive = true;
        isChaining = false;
        isDrawingCurve = false;
        holdTriggered = false;

        phase = SwipePhase.Idle;
        currentDirection = SwipeDirection.None;
        swipeStart = position;
        pressStartTime = Time.unscaledTime;
        maxProjection = 0f;

        gesturePath.Clear();
        gesturePath.Add(position);
    }

    private void HandlePointerMove(Vector2 position)
    {
        float threshold = SwipeThreshold;

        if (gesturePath.Count == 0 || (position - gesturePath[gesturePath.Count - 1]).sqrMagnitude > 16f)
            gesturePath.Add(position);

        if (isDrawingCurve) return;

        if (phase == SwipePhase.Idle)
        {
            Vector2 delta = position - swipeStart;
            if (Mathf.Abs(delta.x) > threshold || Mathf.Abs(delta.y) > threshold)
            {
                currentDirection = GetDirection(delta);
                phase = SwipePhase.Swiping;
                maxProjection = ProjectOnDirection(currentDirection, delta);
                peakDeltaX = delta.x;
                peakPosition = position;
            }
            return;
        }

        if (phase == SwipePhase.Swiping)
        {
            Vector2 delta = position - swipeStart;
            float projection = ProjectOnDirection(currentDirection, delta);

            if (projection > maxProjection)
            {
                maxProjection = projection;
                peakDeltaX = delta.x;
                peakPosition = position;
            }

            if (maxProjection - projection > threshold * 0.85f)
            {
                int jumpSide = GetJumpSide(currentDirection, peakDeltaX, maxProjection);
                pendingDirection = SwipeDirection.None;

                if (CircleArmed && !isChaining && LooksLikeCurve(position))
                {
                    isDrawingCurve = true;
                    fallbackJumpSide = jumpSide;
                    return;
                }

                TriggerDirectionAction(currentDirection, jumpSide);
                phase = SwipePhase.Chaining;
                pullbackDirection = GetOppositeDirection(currentDirection);
                chainAnchor = position;
            }
            return;
        }

        Vector2 chainDelta = position - chainAnchor;
        if (ProjectOnDirection(pullbackDirection, chainDelta) > 0f)
        {
            chainAnchor = position;
            return;
        }

        if (Mathf.Abs(chainDelta.x) > threshold || Mathf.Abs(chainDelta.y) > threshold)
        {
            swipeStart = chainAnchor;
            currentDirection = GetDirection(chainDelta);

            if (currentDirection == pullbackDirection)
            {
                chainAnchor = position;
                return;
            }

            phase = SwipePhase.Swiping;
            isChaining = true;
            maxProjection = ProjectOnDirection(currentDirection, chainDelta);
            peakDeltaX = chainDelta.x;
            peakPosition = position;
        }
    }

    private void HandlePointerUp()
    {
        if (!isPointerActive) return;
        isPointerActive = false;

        if (isDrawingCurve)
        {
            isDrawingCurve = false;
            if (IsCircleGesture()) TriggerAction(GameAction.Special);
            else TriggerDirectionAction(currentDirection, fallbackJumpSide);
            return;
        }

        if (phase == SwipePhase.Idle && !holdTriggered)
        {
            float now = Time.unscaledTime;
            if (now - lastTapTime < doubleTapWindow &&
                Vector2.Distance(lastTapPosition, swipeStart) < SwipeThreshold * 3f)
            {
                lastTapTime = -10f;
                TriggerAction(GameAction.Attack);
            }
            else
            {
                lastTapTime = now;
                lastTapPosition = swipeStart;
            }
            return;
        }

        if (phase == SwipePhase.Swiping && !isChaining)
        {
            if (pendingDirection != SwipeDirection.None &&
                pendingDirection == GetOppositeDirection(currentDirection) &&
                Time.unscaledTime - pendingSwipeTime < reverseSwipeWindow)
            {
                SwipeDirection directionToFire = pendingDirection;
                pendingDirection = SwipeDirection.None;
                TriggerDirectionAction(directionToFire, 0);
            }
            else
            {
                pendingDirection = currentDirection;
                pendingSwipeTime = Time.unscaledTime;
            }
        }
    }

    private void TriggerDirectionAction(SwipeDirection direction, int jumpSide)
    {
        switch (direction)
        {
            case SwipeDirection.Right:
                TriggerAction(GameAction.Right);
                break;
            case SwipeDirection.Left:
                TriggerAction(GameAction.Left);
                break;
            case SwipeDirection.Down:
                TriggerAction(GameAction.Crouch);
                break;
            case SwipeDirection.Up:
                if (jumpSide > 0) TriggerAction(GameAction.JumpRight);
                else if (jumpSide < 0) TriggerAction(GameAction.JumpLeft);
                else TriggerAction(GameAction.Jump);
                break;
        }
    }

    private void TriggerAction(GameAction action)
    {
        OnAction?.Invoke(action);
    }

    private bool LooksLikeCurve(Vector2 position)
    {
        Vector2 deltaFromPeak = position - peakPosition;
        float pullback = -ProjectOnDirection(currentDirection, deltaFromPeak);
        float lateral = currentDirection == SwipeDirection.Left || currentDirection == SwipeDirection.Right
            ? Mathf.Abs(deltaFromPeak.y)
            : Mathf.Abs(deltaFromPeak.x);

        return lateral > pullback * 0.75f && lateral > SwipeThreshold * 0.8f;
    }

    private bool IsCircleGesture()
    {
        if (gesturePath.Count < 8) return false;

        Vector2 center = Vector2.zero;
        for (int i = 0; i < gesturePath.Count; i++)
            center += gesturePath[i];
        center /= gesturePath.Count;

        float totalSweepAngle = 0f;
        float averageRadius = 0f;
        Vector2 previousVector = gesturePath[0] - center;

        for (int i = 1; i < gesturePath.Count; i++)
        {
            Vector2 currentVector = gesturePath[i] - center;
            totalSweepAngle += Vector2.SignedAngle(previousVector, currentVector);
            averageRadius += currentVector.magnitude;
            previousVector = currentVector;
        }
        averageRadius /= gesturePath.Count;

        float polygonArea = 0f;
        for (int i = 0; i < gesturePath.Count; i++)
        {
            Vector2 p0 = gesturePath[i];
            Vector2 p1 = gesturePath[(i + 1) % gesturePath.Count];
            polygonArea += p0.x * p1.y - p1.x * p0.y;
        }
        polygonArea = Mathf.Abs(polygonArea) * 0.5f;

        float circleFillRatio = polygonArea / Mathf.Max(1f, Mathf.PI * averageRadius * averageRadius);
        return Mathf.Abs(totalSweepAngle) >= 240f &&
               averageRadius > SwipeThreshold * 0.55f &&
               circleFillRatio > 0.62f;
    }

    private static int GetJumpSide(SwipeDirection direction, float deltaX, float projection)
    {
        if (direction != SwipeDirection.Up || Mathf.Abs(deltaX) <= projection * 0.45f)
            return 0;

        return (int)Mathf.Sign(deltaX);
    }

    private static SwipeDirection GetDirection(Vector2 delta)
    {
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            return delta.x > 0f ? SwipeDirection.Right : SwipeDirection.Left;

        return delta.y > 0f ? SwipeDirection.Up : SwipeDirection.Down;
    }

    private static float ProjectOnDirection(SwipeDirection direction, Vector2 vector)
    {
        switch (direction)
        {
            case SwipeDirection.Right: return vector.x;
            case SwipeDirection.Left: return -vector.x;
            case SwipeDirection.Up: return vector.y;
            case SwipeDirection.Down: return -vector.y;
            default: return 0f;
        }
    }

    private static SwipeDirection GetOppositeDirection(SwipeDirection direction)
    {
        switch (direction)
        {
            case SwipeDirection.Right: return SwipeDirection.Left;
            case SwipeDirection.Left: return SwipeDirection.Right;
            case SwipeDirection.Up: return SwipeDirection.Down;
            case SwipeDirection.Down: return SwipeDirection.Up;
            default: return SwipeDirection.None;
        }
    }
}