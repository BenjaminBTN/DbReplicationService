using System;

namespace DbReplicationService.Domain.Entities
{
    public class Command
    {
        public int CmdId { get; set; }
        public short? CmdType { get; set; }
        public DateTime? Date { get; set; }
        public short? Source { get; set; }
        public short? Target { get; set; }
        public short? Metor { get; set; }
        public short? UserId { get; set; }
        public short? P1 { get; set; }
        public int? P2 { get; set; }
        public short? P3 { get; set; }
        public short? P4 { get; set; }
        public string? S1 { get; set; }
        public string? S2 { get; set; }
        public bool? B1 { get; set; }
        public bool? IsDone { get; set; }
        public bool? IsExecuting { get; set; }
    }
}
