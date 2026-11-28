using UnityEngine;
using UnityEngine.EventSystems;

namespace MazeHunter
{
    /// <summary>
    /// Small polish for every button: it grows slightly on hover and plays
    /// hover / click sounds. Uses unscaled time so it also works while paused.
    /// </summary>
    public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] float hoverScale = 1.07f;
        [SerializeField] float speed = 12f;

        Vector3 baseScale;
        float targetScale = 1f;

        void Awake() { baseScale = transform.localScale; }

        void OnDisable()
        {
            targetScale = 1f;
            transform.localScale = baseScale;
        }

        void Update()
        {
            Vector3 target = baseScale * targetScale;
            transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * speed);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            targetScale = hoverScale;
            AudioManager.Play(SoundId.UiHover);
        }

        public void OnPointerExit(PointerEventData eventData) { targetScale = 1f; }

        public void OnPointerClick(PointerEventData eventData) { AudioManager.Play(SoundId.UiClick); }
    }
}
