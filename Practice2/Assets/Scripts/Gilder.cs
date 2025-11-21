using System;
using UnityEngine;


[RequireComponent (typeof(Rigidbody))]
public class Gilder : MonoBehaviour
{
    [SerializeField] private Transform _wingCP;

    [Header("Плотность воздуха")]
    [SerializeField] private float _airDensity = 1.225f;

    [Header("Аэродиномические характеристики крыла")]
    [SerializeField] private float _wingArea = 1.5f;
    [SerializeField] private float _wingAspect = 8.0f;

    [SerializeField] private float _wingCDD = 0.02f;

    [SerializeField] private float _wingClaplha = 5.5f;

    private Rigidbody _rigidbody;


    private Vector3 _vPoint;
    private Vector3 _worldVelocity;
    private float _speadMS;
    private float _alphaRad;

    private float _cl, _cd, _qDyn, _lMag, _dMag, _qlidek;
    private bool IsGround;
    private float _startPosition;
    
    private JetEngine _jetEngine;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        
        if (_jetEngine == null)
        {
            _jetEngine = GetComponent<JetEngine>();
        }
    }


    private void FixedUpdate()
    {
        // скорость в точке крыла

        if (transform.position.y - 0.5f > _startPosition && IsGround)
        {
            //_wingCP.localEulerAngles = new Vector3(0, 180, 0);
        }
        
        _vPoint = _rigidbody.GetPointVelocity(_wingCP.position);
        _speadMS = _vPoint.magnitude;

        Vector3 flowDir = (-_vPoint).normalized;
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;
        Vector3 ySpan = _wingCP.right;


        float flowX = Vector3.Dot(lhs:flowDir, rhs:xChord);
        float flowZ = Vector3.Dot(lhs:flowDir, rhs:zUP);
        _alphaRad = Mathf.Atan2(y: flowZ, flowX);

        _cl = _wingClaplha * _alphaRad;
        _cd = _wingCDD + _cl * _cl / (Mathf.PI*_wingAspect * 0.85f);


        _qDyn = 0.5f * _airDensity * _speadMS * _speadMS;
        _lMag = _qDyn * _wingArea * _cl;
        _dMag = _qDyn * _wingArea * _cd;


        Vector3 Ddir = -flowDir;


        Vector3 liftDir = Vector3.Cross(lhs: flowDir, rhs:ySpan);
        liftDir.Normalize();
        

        Vector3 L = _lMag * liftDir;
        Vector3 D = _dMag * Ddir;


        _rigidbody.AddForceAtPosition(L + D, _wingCP.position, ForceMode.Force);

        // _worldVelocity = _rigidbody.linearVelocity;
        //_speadMS = _worldVelocity.magnitude;

    }

    private void StepOne()
    {
        Vector3 xChord = _wingCP.forward;//вдоль хорды
        Vector3 zUP = _wingCP.up;// нормаль к поверхности

        Vector3 flowDir = _speadMS > 0 ? _worldVelocity.normalized : _wingCP.forward;


        float flowX = Vector3.Dot(lhs: flowDir, rhs: xChord);
        float flowZ = Vector3.Dot(lhs: flowDir, rhs: zUP);

        _alphaRad = Mathf.Atan2(y: flowZ, flowX);
    }

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Ground"))
        {
            _startPosition = transform.position.y;
            IsGround = true;
        }
    }

    private void OnGUI()
    {
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.fontSize = 20;
        boxStyle.alignment = TextAnchor.UpperCenter;
        boxStyle.normal.background = MakeTex(2,2, new Color(0, 0, 0, 0.2f));



        GUI.Box(new Rect(630, 5, 350, 400), "ТЕЛЕМЕТРИЯ", boxStyle);
        GUILayout.BeginArea(new Rect(640, 35, 330, 460));

        GUIStyle boldStyle = new GUIStyle
        {
            fontSize = 18,
            normal = new GUIStyleState { textColor = new Color(115f/255, 182f/255, 233f/255) },
            alignment = TextAnchor.MiddleCenter,
        };
        
        GUIStyle style = new GUIStyle
        {
            fontSize = 16,
            normal = new GUIStyleState { textColor = Color.white },
        };

        GUILayout.Label("Общие параметры", boldStyle);
        
        GUILayout.Space(10);
        
        GUILayout.Label(text: $"Скорость: {_speadMS:F1} м/с ({(int)(_speadMS * 3.6f)} км/ч)", style);
        GUILayout.Label(text: $"Высота: {transform.position.y:F1} м", style);
        GUILayout.Label(text: $"Вертикальная скорость: {_rigidbody.linearVelocity.y:F1} м/с", style);
    
        GUILayout.Space(10);
        
        GUILayout.Label("Аэродинамика", boldStyle);
        
        GUILayout.Space(10);
        
        GUILayout.Label(text: $"Угол атаки: {_alphaRad * Mathf.Rad2Deg:F1}°", style); 
        GUILayout.Label(text: $"Коэф. подъемной силы (Cl): {_cl:F2}", style);
        GUILayout.Label(text: $"Коэф. сопротивления (Cd): {_cd:F3}", style);
        GUILayout.Label(text: $"Аэродинамическое качество (К): {_qlidek:F1}", style);
        GUILayout.Label(text: $"Подъемная сила: {(int)_lMag} Н", style);
        GUILayout.Label(text: $"Сила сопротивления: {(int)_dMag} Н", style);
        GUILayout.Label(text: $"Динамический напор: {(int)_qDyn} Па", style);
    
        GUILayout.Space(10);
        
        if (_jetEngine != null)
        {
            GUILayout.Label("Двигатель", boldStyle);
            
            GUILayout.Space(10);
            
            GUILayout.Label(text: $"Тяга: {_jetEngine._throttle01:P0}", style);
            GUILayout.Label(text: $"Форсаж: {(_jetEngine._afterBurner ? "ВКЛ" : "ВЫКЛ")}", style);
            GUILayout.Label(text: $"Сила тяги: {(int)_jetEngine._lastAppliedThrust} Н", style);
        }

        GUILayout.EndArea();
    }

    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++)
            pix[i] = col;
        
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }

}