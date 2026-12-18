using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [CreateAssetMenu(menuName = "Arena Survival/Lab9 Weapon Data")]
    public sealed class ArenaWeaponData : ScriptableObject
    {
        public string displayName = "Пистолет";
        public Sprite weaponIcon;
        public Sprite ammoIcon;
        [Min(1)] public int magazineSize = 12;
        [Min(0)] public int startingReserve = 36;
        [Min(1)] public float roundsPerMinute = 130f;
        public bool automatic;
        [Min(1)] public int damage = 15;
        [Min(1)] public int pellets = 1;
        [Range(0f, 15f)] public float spreadDegrees;
        [Min(0.1f)] public float reloadSeconds = 1.2f;
        [Min(1f)] public float projectileSpeed = 45f;
        public ArenaProjectile projectilePrefab;
    }
}
