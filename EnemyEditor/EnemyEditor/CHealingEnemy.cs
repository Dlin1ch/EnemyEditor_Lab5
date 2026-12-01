using Clicker;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EnemyEditor
{
    public class CHealingEnemy : CEnemy
    {
        private Random rng = new Random();
        public double HealChance { get; private set; }

        public CHealingEnemy(string name, string iconName, BigNumber baseLife, BigNumber gold, double healChance)
            : base(name, iconName, baseLife, gold)
        {
            HealChance = healChance;
        }

        public override void TakeDamage(BigNumber damage)
        {
            // Шанс на лечение
            if (rng.NextDouble() < HealChance)
            {
                CurrentLife = CurrentLife + damage;
                if (CurrentLife > BaseLife) CurrentLife = BaseLife;
            }
            else
            {
                // Обычный урон с защитой от отрицательного значения
                if (CurrentLife < damage) CurrentLife = new BigNumber("0");
                else CurrentLife = CurrentLife - damage;
            }

            // Вызываем событие урона (для обновления UI)
            OnDamagedInvoke(damage);
        }
    }
}
