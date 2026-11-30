using UnityEngine;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// Tüm menü ekranlarında sol üstte yer alan ortak "GERİ DÖN" butonunu UIManager.NavigateBack() çağrısına bağlar.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuBackNavigationButton : MonoBehaviour
    {
        private void Awake()
        {
            var btn = GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(OnBackClicked);
            }
        }

        private static void OnBackClicked()
        {
            UIManager.Instance?.NavigateBack();
        }
    }
}
