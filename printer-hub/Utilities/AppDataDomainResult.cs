using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace printer.Utilities
{
    public class AppDataDomainResult : AppDomainResult
    {
        public object Data { get; set; }
    }

    public class AppDataDomainResult<T> : AppDomainResult
    {
        public T Data { get; set; }
    }
    public class AppListDataDomainResult<T> : AppDomainResult
    {
        public IList<T> Data { get; set; }
    }
}
