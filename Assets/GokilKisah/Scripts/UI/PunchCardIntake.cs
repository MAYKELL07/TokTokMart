using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GokilKisah
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class PunchCardIntake : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const float SwipeDistance = 96f;
        const float DragLimit = 260f;

        RectTransform card, intake;
        CanvasGroup controls;
        Button punch;
        Action startShift;
        Coroutine movement;
        Vector2 home, press;
        Vector3 homeScale;
        int? pointerId;
        float travel;
        bool inserting;

        internal void Connect(RectTransform map, Button playButton, Action start)
        {
            card = (RectTransform)transform;
            intake = (RectTransform)card.parent;
            home = card.anchoredPosition;
            homeScale = card.localScale;
            controls = map.GetComponent<CanvasGroup>();
            if (!controls) controls = map.gameObject.AddComponent<CanvasGroup>();
            punch = playButton;
            startShift = start;
            punch.onClick.AddListener(Insert);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (pointerId.HasValue || inserting || !punch || !punch.IsInteractable()
                || eventData.button != PointerEventData.InputButton.Left
                || !TryPoint(eventData, eventData.pressPosition, out press)) return;

            StopMovement();
            pointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pointerId != eventData.pointerId || !TryPoint(eventData, eventData.position, out var position)) return;
            SetTravel(Mathf.Clamp(press.y - position.y, 0f, DragLimit));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (pointerId != eventData.pointerId) return;
            pointerId = null;
            if (TryPoint(eventData, eventData.position, out var position))
            {
                Vector2 swipe = press - position;
                if (swipe.y >= SwipeDistance && swipe.y > Mathf.Abs(swipe.x))
                {
                    Insert();
                    return;
                }
            }
            movement = StartCoroutine(Slide(0f, .2f, false));
        }

        bool TryPoint(PointerEventData eventData, Vector2 screenPoint, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(intake, screenPoint, eventData.pressEventCamera, out point);

        void Insert()
        {
            if (inserting || pointerId.HasValue || !punch.IsInteractable()) return;
            StopMovement();
            inserting = true;
            controls.interactable = false;
            movement = StartCoroutine(Slide(intake.rect.height + home.y + 4f, .48f, true));
        }

        IEnumerator Slide(float destination, float duration, bool commit)
        {
            float from = travel;
            float started = Time.unscaledTime;
            while (Time.unscaledTime - started < duration)
            {
                float progress = (Time.unscaledTime - started) / duration;
                SetTravel(Mathf.Lerp(from, destination, Mathf.SmoothStep(0f, 1f, progress)));
                yield return null;
            }
            SetTravel(destination);
            if (commit) yield return new WaitForSecondsRealtime(.12f);
            movement = null;
            if (commit) startShift();
        }

        void SetTravel(float distance)
        {
            travel = distance;
            float scale = Mathf.Lerp(1f, .87f, Mathf.InverseLerp(55f, DragLimit, distance));
            card.localScale = new Vector3(homeScale.x * scale, homeScale.y * scale, homeScale.z);
            float inset = card.rect.width * homeScale.x * (1f - scale) * .5f;
            card.anchoredPosition = home + new Vector2(inset, -distance);
        }

        void StopMovement()
        {
            if (movement == null) return;
            StopCoroutine(movement);
            movement = null;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused || !pointerId.HasValue) return;
            pointerId = null;
            SetTravel(0f);
        }

        void OnDisable()
        {
            if (!card) return;
            StopMovement();
            pointerId = null;
            inserting = false;
            controls.interactable = true;
            SetTravel(0f);
        }
    }
}
