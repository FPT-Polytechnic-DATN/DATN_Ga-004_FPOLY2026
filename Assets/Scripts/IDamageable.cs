/// <summary>
/// Anything that can lose health. Implement this on your player's health script
/// so the zombie explosion and blood pools can hurt it.
/// </summary>
public interface IDamageable
{
    void TakeDamage(float amount);
}
