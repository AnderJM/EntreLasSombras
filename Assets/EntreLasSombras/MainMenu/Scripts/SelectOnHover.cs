using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EntreLasSombras.MainMenu
{
    /// <summary>Mouse hover moves the keyboard focus, so one cream stroke marks both.</summary>
    [RequireComponent(typeof(Selectable))]
    public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
    {
        static bool s_blocked;
        static Vector2 s_blockPos;

        /// <summary>
        /// After a panel swap the item now under a still cursor gets a pointer-enter; ignore it
        /// until the mouse actually moves, so the panel's default focus stays.
        /// </summary>
        public static void BlockUntilPointerMoves()
        {
            s_blocked = Pointer.current != null;
            if (s_blocked) s_blockPos = Pointer.current.position.ReadValue();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (s_blocked)
            {
                if ((eventData.position - s_blockPos).sqrMagnitude < 9f) return;
                s_blocked = false;
            }
            var s = GetComponent<Selectable>();
            if (s != null && s.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
