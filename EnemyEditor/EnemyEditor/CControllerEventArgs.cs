using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Shapes;
using System.Windows.Controls;

namespace EnemyEditor
{
    public class CControllerEventArgs : EventArgs
    {
        public string msg = "";
        public Ellipse sprite; // Для сфер

        public CControllerEventArgs(Ellipse sprite)
        {
            this.sprite = sprite;
        }
    }
}
