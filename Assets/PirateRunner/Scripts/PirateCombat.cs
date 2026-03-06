using UnityEngine;
using RedRunner.Characters;

public class PirateCombat : MonoBehaviour
{
    [Header("Referencias")]
    public PirateAnimator pirateAnimator;
    public RedCharacter redCharacter;

    [Header("Ataque CaC (Sable)")]
    public Transform attackPoint;
    public float attackRange = 0.6f;
    public int attackDamage = 1;
    public float attackCooldown = 0.6f;
    public LayerMask enemyLayer;

    [Header("Disparo (Pistola)")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float shootCooldown = 0.8f;

    private float nextAttackTime = 0f;
    private float nextShootTime = 0f;

    void Update()
    {
        // Quitamos la comprobación de IsDead por ahora para depurar
        if (redCharacter == null) return;

        if (Input.GetKeyDown(KeyCode.E) && Time.time >= nextAttackTime)
        {
            SaberAttack();
            nextAttackTime = Time.time + attackCooldown;
        }

        if (Input.GetKeyDown(KeyCode.Q) && Time.time >= nextShootTime)
        {
            PistolShoot();
            nextShootTime = Time.time + shootCooldown;
        }
    }

    void SaberAttack()
    {
        if (pirateAnimator != null)
            pirateAnimator.PlayOnce("Pirat01_Attack-Sable");

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            attackPoint.position, attackRange, enemyLayer);

        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy = hit.GetComponent<EnemyHealth>();
            if (enemy != null)
                enemy.TakeDamage(attackDamage);
        }
    }

    void PistolShoot()
    {
        if (pirateAnimator != null)
            pirateAnimator.PlayOnce("Pirat01_Attack-Pistol");

        if (bulletPrefab == null || firePoint == null) return;

        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        Bullet b = bullet.GetComponent<Bullet>();
        
        if (b != null)
        {
            bool facingRight = transform.localScale.x > 0;
            b.SetDirection(facingRight);
        }

        // Ignorar colisión entre bala y todos los colliders del jugador
        Collider2D bulletCol = bullet.GetComponent<Collider2D>();
        if (bulletCol != null)
        {
            Collider2D[] playerCols = redCharacter.GetComponentsInChildren<Collider2D>();
            foreach (Collider2D pc in playerCols)
            {
                Physics2D.IgnoreCollision(bulletCol, pc);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
    }
}
