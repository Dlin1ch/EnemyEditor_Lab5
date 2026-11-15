using Clicker;
using System;

namespace EnemyEditor
{
    public abstract class CEnemy : IEnemy
    {
        // Делегат и событие для урона
        public delegate void EnemyDamagedHandler(object sender, EnemyEventArgs e);
        public event EnemyDamagedHandler? OnDamaged;

        public string Name { get; private set; }
        public string IconName { get; private set; }
        public BigNumber BaseLife { get; private set; }
        public BigNumber CurrentLife { get; protected set; }
        public BigNumber Gold { get; private set; }

        protected CEnemy(string name, string iconName, BigNumber baseLife, BigNumber gold)
        {
            Name = name;
            IconName = iconName;
            BaseLife = baseLife.Clone();
            CurrentLife = baseLife.Clone();
            Gold = gold;
        }

        public virtual void TakeDamage(BigNumber damage)
        {
            // Защита от ухода в минус
            if (CurrentLife < damage)
            {
                CurrentLife = new BigNumber("0");
            }
            else
            {
                CurrentLife = CurrentLife - damage;
            }

            OnDamagedInvoke(damage);
        }

        // Защищенный метод для вызова события (доступен наследникам)
        protected void OnDamagedInvoke(BigNumber damage)
        {
            OnDamaged?.Invoke(this, new EnemyEventArgs(damage, CurrentLife));
        }

        public bool IsDead()
        {
            return CurrentLife.ToString() == "0" || CurrentLife < new BigNumber("1");
        }
    }
}