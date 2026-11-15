using Clicker;
using System;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EnemyEditor
{
    public class EnemyEventArgs : EventArgs
    {
        public BigNumber Damage { get; }
        public BigNumber CurrentLife { get; }

        public EnemyEventArgs(BigNumber damage, BigNumber currentLife)
        {
            Damage = damage;
            CurrentLife = currentLife;
        }
    }
}
