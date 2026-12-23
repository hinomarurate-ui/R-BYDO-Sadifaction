using UnityEngine;
using UnityEngine.Serialization;

public class PlayerShooter : MonoBehaviour
{
    [SerializeField]
    [FormerlySerializedAs("ShotPoint")]
    Transform shotPoint;

    [SerializeField]
    [FormerlySerializedAs("BydoShot")]
    GameObject bulletPrefab;

    [SerializeField]
    [FormerlySerializedAs("BulletSpeed")]
    float bulletSpeed = 12f;

    [SerializeField]
    [FormerlySerializedAs("ShotCooltime")]
    float shotCooldown = 0.1f;

    [SerializeField]
    [FormerlySerializedAs("AimDeadzone")]
    float aimDeadzone = 0.2f;

    [SerializeField]
    [FormerlySerializedAs("ShotS")]
    AudioClip shotSound;

    [Header("Shot Origin Offset")]
    [SerializeField] Vector2 horizontalShotOffset = new Vector2(-0.34f,0.43f);
    [SerializeField] Vector2 diagonalUpShotOffset = new Vector2(-0.82f,1.47f);
    [SerializeField] Vector2 upShotOffset = new Vector2(-2.56f,1.96f);
    [SerializeField] Vector2 diagonalDownShotOffset = new Vector2(-0.55f,-0.89f);
    [SerializeField] Vector2 downShotOffset = new Vector2(-1.35f,-1.68f);

    [Header("Alternating Shot")]
    [SerializeField] float alternatingShotCooldown = 0.25f; 
    [SerializeField] float parallelShotSpacing = 0.65f;
    [SerializeField] float splitShotSpacing = 1.5f;
    public int shotType;
    bool splitNextShot;

    [Header("Blue Shot")]
    [SerializeField] GameObject BlueBulletPrefab;
    [SerializeField] float blueCooldown = 0.4f;
    [SerializeField] float blueAngle = 20f;    

    AudioSource audioSource;
    Transform ownerTransform;
    float nextShotTime;
    PlayerController playerController;


    void Awake()
    {
        ownerTransform = transform;
        audioSource = GetComponent<AudioSource>();
        playerController = GetComponent<PlayerController>();
    }

    void Update()
    {
        if(Input.GetKey(KeyCode.Z))
        {
            Vector2 direction = GetShotDirection();
            var shot = GetShotPose(direction);
            if(playerController != null)
            {
                playerController.SetShotAnimation(true,shot.animationIndex,direction.x);
            }

            TryShoot(direction, shot.offset);
        }

        else if(playerController != null)
        {
            playerController.SetShotAnimation(false);
        }
    }

    void OnDisable()
    {
        if(playerController != null)
        {
            playerController.SetShotAnimation(false);
        }
    }

    void TryShoot(Vector2 direction, Vector2 offset)
    {
        if(Time.time < nextShotTime || bulletPrefab == null || shotPoint == null)
        {
            return;
        }

        float cooldown = shotCooldown;
        if(shotType == 1)
        {
            cooldown = alternatingShotCooldown;
        }
        if(shotType == 2)
        {
            cooldown = blueCooldown;
        }
        nextShotTime = Time.time + cooldown;
        
        PlayShotSound();

        float heightOffset = playerController != null ? playerController.CrouchShotOffset : 0f;
        Vector3 localShotPosition = ownerTransform.InverseTransformPoint(shotPoint.position) + (Vector3)offset;
        if(direction.x != 0f && Mathf.Sign(direction.x) != FacingDirection())
        {
            localShotPosition.x = -localShotPosition.x;
        }
        Vector3 shotPosition = ownerTransform.TransformPoint(localShotPosition) + Vector3.up * heightOffset;
        if(shotType == 1)
        {
            float spacing = splitNextShot ? splitShotSpacing : parallelShotSpacing;
            Vector3 sideOffset = new Vector2(-direction.y, direction.x) * (spacing * 0.5f);
            FireBullet(shotPosition + sideOffset, direction);
            FireBullet(shotPosition - sideOffset, direction);
            splitNextShot = !splitNextShot;
            return;
        }
        if(shotType == 2)
        {
            for (int i = -1; i <= 1; i++)
            {
                Vector2 shotDirection = Quaternion.Euler(0f,0f,blueAngle * i) * direction;
                GameObject BlueBullet = Instantiate(BlueBulletPrefab, shotPosition, Quaternion.identity);
                BlueBullet.GetComponent<BlueShot>().Init(shotDirection);
            }
            return;
        }
        FireBullet(shotPosition, direction);
    }

    void FireBullet(Vector3 shotPosition, Vector2 direction)
    {
        GameObject bulletObject = Instantiate(bulletPrefab, shotPosition, Quaternion.identity);
        PlayerBullet bullet = bulletObject.GetComponent<PlayerBullet>();
        if(bullet != null)
        {
            bullet.Init(direction, bulletSpeed);
        }
    }

    (int animationIndex,Vector2 offset) GetShotPose(Vector2 direction)
    {
        if(direction.y > 0f)
        {
            return direction.x == 0f ? (2, upShotOffset) : (1, diagonalUpShotOffset);
        }

        if(direction.y < 0f)
        {
            return direction.x == 0f ? (4, downShotOffset) : (3, diagonalDownShotOffset);
        }

        return (0, horizontalShotOffset);
    }

    Vector2 GetShotDirection()
    {
        if(Input.GetKey(KeyCode.B) && Input.GetKey(KeyCode.LeftArrow) && Input.GetKey(KeyCode.UpArrow))
        {
            return new Vector2(-1f ,1f).normalized;
        }
        float inputX = NormalizeAxis(Input.GetAxisRaw("Horizontal"));
        float inputY = NormalizeAxis(Input.GetAxisRaw("Vertical"));
        Vector2 inputDirection = new Vector2(inputX, inputY);

        if(inputDirection.sqrMagnitude > 0f)
        {
            return inputDirection.normalized;
        }

        return new Vector2(FacingDirection(), 0f);
    }

    float NormalizeAxis(float axis)
    {
        return Mathf.Abs(axis) <= aimDeadzone ? 0f : Mathf.Sign(axis);
    }

    float FacingDirection()
    {
        float direction = Mathf.Sign(ownerTransform.localScale.x);
        return direction == 0f ? 1f : direction;
    }

    void PlayShotSound()
    {
        if(audioSource != null && shotSound != null)
        {
            audioSource.PlayOneShot(shotSound, 0.5f);
        }
    }
}
