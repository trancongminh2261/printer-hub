using MonaPrinterHub.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace printer.Models
{
    public class LogPrintWithVersionResponse
    {
        public long? Version { get; set; }
        public List<PrintCommand> PrintCommands { get; set; }
    }
}
