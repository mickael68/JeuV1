using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Anime un personnage humanoïde (contrôleur "Humain") d'après sa vitesse réelle :
/// attente, marche, course. À l'arrêt, regarde parfois autour de lui.
/// Le déplacement reste piloté par le NavMeshAgent (pas de root motion).
/// </summary>
public class NPCAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float lookAroundMin = 8f;
    [SerializeField] private float lookAroundMax = 18f;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int LookId = Animator.StringToHash("Look");

    private NavMeshAgent _agent;
    private Vector3 _lastPos;
    private float _speed;
    private float _idleTimer;
    private float _nextLook;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        _agent = GetComponent<NavMeshAgent>();
        _lastPos = transform.position;
        _nextLook = Random.Range(lookAroundMin, lookAroundMax);
        if (animator != null) animator.applyRootMotion = false;
    }

    private void Update()
    {
        if (animator == null || Time.deltaTime <= 0f) return;

        // Vitesse horizontale réellement parcourue (marche aussi si l'agent est déplacé autrement)
        Vector3 d = transform.position - _lastPos;
        d.y = 0f;
        _lastPos = transform.position;
        float target = d.magnitude / Time.deltaTime;
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh && _agent.isStopped) target = 0f;
        _speed = Mathf.Lerp(_speed, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
        animator.SetFloat(SpeedId, _speed < 0.05f ? 0f : _speed);

        if (_speed < 0.1f)
        {
            _idleTimer += Time.deltaTime;
            if (_idleTimer >= _nextLook)
            {
                animator.SetTrigger(LookId);
                _idleTimer = 0f;
                _nextLook = Random.Range(lookAroundMin, lookAroundMax);
            }
        }
        else _idleTimer = 0f;
    }
}
