using UnityEngine;

public class IdleEffectComponent : MonoBehaviour
{
    [SerializeField]
    private Transform _rotationOrigin;

    [SerializeField]
    private float _frequencyMultiplier = 1f;

    [SerializeField]
    private Vector2 _frequency = Vector2.one;

    [SerializeField]
    private Vector2 _amplitude = Vector2.one;

    [SerializeField]
    private float _phaseShift = Mathf.PI / 2;

    [SerializeField]
    private int _resolution = 1;

    private Vector2 _currentVector;

    private void Update()
    {
        var t = Time.time * _frequencyMultiplier;
        _currentVector = LissajousCurve(t);

        if (_rotationOrigin != null)
        {
            _rotationOrigin.localRotation = Quaternion.Euler(_currentVector.y, _currentVector.x, 0);
        }
    }

    private void OnDrawGizmos()
    {
        var step = 360f / _resolution;

        for (int i = 0; i < _resolution; i++)
        {
            var angle0 = i * step * Mathf.Deg2Rad;
            var angle1 = (i + 1) * step * Mathf.Deg2Rad;
            var t0 = LissajousCurve(angle0);
            var t1 = LissajousCurve(angle1);

            Gizmos.DrawLine(t0, t1);
        }

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(_currentVector, 0.25f);
    }

    private Vector2 KindaInfiniteMovement(float t)
    {
        float x = Mathf.Cos(t) * _amplitude.x;
        float y = Mathf.Sin(t * 2) * _amplitude.y;
        return new Vector2(x, y);
    }

    // https://en.wikipedia.org/wiki/Lissajous_curve#Examples
    private Vector2 LissajousCurve(float t)
    {
        float x = _amplitude.x * Mathf.Sin(_frequency.x * t + _phaseShift);
        float y = _amplitude.y * Mathf.Sin(_frequency.y * t);
        return new Vector2(x, y);
    }
}
