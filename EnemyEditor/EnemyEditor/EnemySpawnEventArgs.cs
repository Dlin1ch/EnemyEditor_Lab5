using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EnemyEditor
{
    public class EnemySpawnEventArgs : EventArgs
    {
        public IEnemy NewEnemy { get; }

        public EnemySpawnEventArgs(IEnemy newEnemy)
        {
            NewEnemy = newEnemy;
        }
    }
}
