using System;
using System.Collections.Generic;
using System.Text;

namespace AgendaBoaAPK.Models
{
    public class PedidoItem
    {
        public int Id { get; set; }
        public int? ClienteId { get; set; }
        public string ClienteNome { get; set; } = "Cliente não informado";
        public string Descricao { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public DateTime DataHora { get; set; }
        public string Forma { get; set; } = "Pix";
        public string Status { get; set; } = "A receber";

        public bool IsRecebido => string.Equals(Status, "Recebido", StringComparison.OrdinalIgnoreCase);
        public string ValorFormatado => $"R$ {Valor:F2}";
        public string DataFormatada => DataHora.ToString("dd/MM/yyyy");
    }
}
