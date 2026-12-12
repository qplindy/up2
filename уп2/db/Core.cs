using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace уп2.db
{
    internal class Core 
    {
        public static BicyclesDBEntities Context = new BicyclesDBEntities();

        public static Users CurrentUser = null;
    }
}
