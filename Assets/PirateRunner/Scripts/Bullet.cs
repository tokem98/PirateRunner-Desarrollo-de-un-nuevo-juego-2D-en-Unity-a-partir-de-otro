using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 12f;
    public int damage = 1;
    public float lifetime = 3f;

    private bool facingRight = true;
    private Collider2D ownerCollider;

    public void SetDirection(bool isFacingRight)
    {
        facingRight = isFacingRight;
    }

    public void SetOwner(Collider2D owner)
    {
        ownerCollider = owner;
    }

    private bool canCollide = false;

    void Start()
    {
        float dir = facingRight ? 1f : -1f;
        GetComponent<Rigidbody2D>().linearVelocity = new Vector2(speed * dir, 0f);
        Destroy(gameObject, lifetime);
        // Pequeño delay antes de activar colisiones
        Invoke("EnableCollision", 0.1f);
    }

    void EnableCollision()
    {
        canCollide = true;
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (!canCollide) return;
        
        Debug.Log("Bala colisiona con: " + col.gameObject.name);
        if (col.CompareTag("Player")) return;

        EnemyHealth enemy = col.GetComponent<EnemyHealth>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        Destroy(gameObject);
    }
}
