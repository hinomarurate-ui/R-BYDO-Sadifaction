using UnityEngine;

public class BlueShot : MonoBehaviour
{
    [SerializeField] int damage = 5;
    [SerializeField] int splitDamage = 1;
    [SerializeField] float speed = 12f;
    [SerializeField] float lifeTime = 3f;
    [SerializeField] float waveWidth = 6f;
    [SerializeField] float waveSpeed = 15f;
    [SerializeField] float searchRadius = 6f;
    [SerializeField] float turnSpeed = 360f;
    [SerializeField] float splitAngle = 45f;
    [SerializeField] float splitTurnSpeed = 720f;

    Rigidbody2D body;
    Vector2 direction;
    EnemyHealth target;
    EnemyHealth ignoreEnemy;
    bool canSplit = true;
    float startTime;

    public void Init(Vector2 launchDirection)
    {
        body = GetComponent<Rigidbody2D>();
        direction = launchDirection.normalized;
        startTime = Time.time;
        Destroy(gameObject, lifeTime);
    }

    void FixedUpdate()
    {
        if(target == null || target.IsDead)
        {
            target = FindEnemy();
        }

        Vector2 velocity;
        if(target != null)
        {
            Vector2 toTarget = ((Vector2)target.transform.position - body.position).normalized;
            direction = Vector3.RotateTowards(direction, toTarget, turnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
            velocity = direction * speed;
        }
        else
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            float wave = Mathf.Sin((Time.time - startTime) * waveSpeed) * waveWidth;
            velocity = direction * speed + side * wave;
        }

        body.velocity = velocity;
        float angle = Mathf.Atan2(-velocity.y, -velocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
        
    }

    EnemyHealth FindEnemy()
    {
        EnemyHealth nearest = null;
        float nearestDistance = searchRadius;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, searchRadius))
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if(enemy == null || enemy.IsDead || enemy == ignoreEnemy)
            {
                continue;
            }

            float distance = Vector2.Distance(transform.position, enemy.transform.position);
            {
                nearestDistance = distance;
                nearest = enemy;
            }
            
        }
        return nearest;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyHealth enemy = collision.GetComponentInParent<EnemyHealth>();
        if(!collision.CompareTag("Enemy") || enemy == null || enemy.IsDead || enemy == ignoreEnemy)
        {
            return;
        }

        DamageRequest request = new DamageRequest(damage, gameObject, collision.bounds.center, 0.3f, 0.2f);
        DamageUtility.TryApplyDamage(collision, request, true, out _);

        if(canSplit)
        {
            Split(splitAngle, enemy);
            Split(-splitAngle, enemy);
        }
        Destroy(gameObject);
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if(collision.CompareTag("Enemy"))
        {
            ignoreEnemy = null;
        }
    }

    void Split(float angle, EnemyHealth hitEnemy)
    {
        BlueShot child = Instantiate(this, transform.position, Quaternion.identity);
        child.canSplit = false;
        child.ignoreEnemy = hitEnemy;
        child.turnSpeed = splitTurnSpeed;
        child.damage = splitDamage;
        child.Init(Quaternion.Euler(0f, 0f, angle) * direction);
    }

}
