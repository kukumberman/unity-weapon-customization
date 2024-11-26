using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SignalReceiverComponent : MonoBehaviour
{
    [SerializeField]
    private UnityEvent<int> _event;

    [SerializeField]
    private Image _img;

    private int _index = -1;

    public void ReceiveSignal()
    {
        _index += 1;

        _event.Invoke(_index);

        if (_img != null)
        {
            var max = 8;
            float h = ((float)_index / max) % 1f;
            _img.color = Color.HSVToRGB(h, 1, 1);
        }
    }

    [ContextMenu(nameof(ResetIndex))]
    public void ResetIndex()
    {
        _index = -1;
    }
}
