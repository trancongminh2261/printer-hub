using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace printer.Utilities
{
    public class AppDomainResult
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = "Thành công";
        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
}
