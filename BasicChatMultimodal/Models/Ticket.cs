using System;
using System.Collections.Generic;
using System.Text;

namespace BasicChatMultimodal.Models;

internal class Ticket
{
    public DateTime Date { get; set; }
    public List<Product> Products { get; set; }
    public decimal Total { get; set; }
    public List<Promotion> Promotions { get; set; }
    public Barcode Barcode { get; set; }
}