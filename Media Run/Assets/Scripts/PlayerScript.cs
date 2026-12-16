using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Steruje ruchem postaci, trybem wejścia oraz reakcjami na triggery i przeszkody.</summary>
public class PlayerScript : MonoBehaviour
{
/// <summary>Określa dostępne akcje logiczne gracza.</summary>
public enum PlayerAction
    {
        Idle,
        ChangeLane1,
        ChangeLane2,
        ChangeLane3,
        Jump,
        Duck
    }

/// <summary>Definiuje powiązanie akcji gracza z klawiszem w trybie klawiaturowym.</summary>
    [Serializable]
    public struct ActionKeyBinding
    {
        public PlayerAction action;
        public KeyCode key;
    }

    [Header("Input Mode")]
    [Tooltip("True = use pose input from PoseClient; False = use keyboard input")]
    public bool usePoseInput = false;

    [Header("Button Mapping")]
    [Tooltip("Configurable key bindings for keyboard mode ('idle' is not bound)")]
    public List<ActionKeyBinding> keyBindings = new List<ActionKeyBinding>
    {
        new ActionKeyBinding { action = PlayerAction.Jump, key = KeyCode.Space }
    };

    public PoseClient poseClient;
    public MapGenerator mapGenerator;

    [Header("Jump Settings")]
    public float jumpForce = 7f;
    public float groundEpsilon = 0.02f;
    [Tooltip("Minimum seconds between jumps when pose input stays 'jump'")]
    public float jumpCooldown = 0.1f;

    private string _activePose = "none";
    private Rigidbody _rb;

    private float _startHeight;
    private float nextAllowedJumpTime = 0f;

/// <summary>Inicjalizuje komponenty, wysokość startową oraz referencje do <see cref="PoseClient"/> i <see cref="MapGenerator"/>.</summary>
    private void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _startHeight = transform.position.y;

        if (poseClient == null)
        {
            poseClient = FindFirstObjectByType<PoseClient>();
        }

        if (mapGenerator == null)
        {
            mapGenerator = FindFirstObjectByType<MapGenerator>();
        }
    }

/// <summary>Ogranicza pozycję Y do wysokości startowej i zeruje prędkość opadania przy ziemi.</summary>
    private void ClampToStartHeight()
    {
        if (transform.position.y < _startHeight)
        {
            Vector3 pos = transform.position;
            pos.y = _startHeight;
            transform.position = pos;
        }

        if (_rb != null && transform.position.y <= _startHeight + groundEpsilon && _rb.linearVelocity.y < 0f)
        {
            Vector3 vel = _rb.linearVelocity;
            vel.y = 0f;
            _rb.linearVelocity = vel;
        }
    }

/// <summary>Aktualizuje wysokość postaci, pobiera wejście i wykonuje wybraną akcję.</summary>
    private void Update()
    {
        ClampToStartHeight();
        PlayerAction action = usePoseInput ? ReadPoseAction() : ReadKeyboardAction();
        ExecuteAction(action);
    }

/// <summary>Zwraca akcję odpowiadającą wciśniętemu klawiszowi z listy <see cref="keyBindings"/>.</summary>
    private PlayerAction ReadKeyboardAction()
    {
        foreach (ActionKeyBinding binding in keyBindings)
        {
            if (binding.action == PlayerAction.Idle)
                continue;

            if (Input.GetKeyDown(binding.key))
            {
                return binding.action;
            }
        }

        return PlayerAction.Idle;
    }

/// <summary>Odczytuje aktualną pozycję z <see cref="PoseClient"/> i mapuje ją na <see cref="PlayerAction"/>.</summary>
    private PlayerAction ReadPoseAction()
    {
        if (poseClient == null)
            return PlayerAction.Idle;

        _activePose = poseClient.latestPosition;

        //Case sensitive for simplicity and use with switch statement
        switch(_activePose)
        {
            case "1":
                return PlayerAction.ChangeLane3;
            case "2":
                return PlayerAction.ChangeLane2;
            case "3":
                return PlayerAction.ChangeLane1;
            case "podskok":
                return PlayerAction.Jump;
            case "uchylenie":
                return PlayerAction.Duck;

        }

        return PlayerAction.Idle;
    }

/// <summary>Wykonuje akcję wskazaną przez <see cref="PlayerAction"/>.</summary>
    private void ExecuteAction(PlayerAction action)
    {
        switch (action)
        {
            case PlayerAction.Jump:
                Jump();
                break;
            case PlayerAction.ChangeLane1:
                ChangeLane(1);
                break;
            case PlayerAction.ChangeLane2:
                ChangeLane(2);
                break;
            case PlayerAction.ChangeLane3:
                ChangeLane(3);
                break;
            case PlayerAction.Idle:
            default:
                break;
        }
    }

/// <summary>Zmienia linie rozgrywki</summary>
    private void ChangeLane(int newLane)
    {
        float targetX = newLane switch
    {
        1 => -3f,
        2 => 0f,
        3 => 3f,
        _ => transform.position.x
    };

    Vector3 pos = transform.position;
    transform.position = new Vector3(targetX, pos.y, pos.z);
    }

/// <summary>Wykonuje skok impulsem fizycznym po spełnieniu warunków czasu odnowienia i wysokości.</summary>
    private void Jump()
    {
        if (Time.time < nextAllowedJumpTime)
        {
            return;
        }

        if (transform.position.y > _startHeight + groundEpsilon)
        {
            return;
        }

        nextAllowedJumpTime = Time.time + jumpCooldown;

        if (_rb != null)
        {
            Vector3 velocity = _rb.linearVelocity;
            if (velocity.y < 0f)
            {
                velocity.y = 0f;
                _rb.linearVelocity = velocity;
            }

            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

/// <summary>Obsługuje wejście w trigger sekcji (<c>SectionTrigger</c>) lub kolizję z przeszkodą (<c>obstacle</c>).</summary>
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("SectionTrigger"))
        {
            OnSectionTriggerHit();
        }
        else if (other.CompareTag("obstacle"))
        {
            OnObstacleHit(other.gameObject);
        }
    }

/// <summary>Wywołuje generowanie kolejnego segmentu trasy w <see cref="MapGenerator"/>.</summary>
    protected virtual void OnSectionTriggerHit()
    {
        mapGenerator.spawnSegment();
    }

/// <summary>Obsługuje zderzenie z obiektem o tagu <c>obstacle</c>.</summary>
    protected virtual void OnObstacleHit(GameObject obstacle)
    {
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            rend.material.color = Color.red;
        }
        //TODO: add obstacle collision handling. Read damage from GameObject's data (scriptable object)
    }
}
