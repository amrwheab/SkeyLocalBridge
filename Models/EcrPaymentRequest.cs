namespace SaaSLocalBridge.Models
{
    public class EcrPaymentRequest
    {
        public decimal Amount { get; set; }
        public int Counter { get; set; }
        public string TransactionId { get; set; } = default!;
        public int Wait { get; set; } = 60;
        public int ApiTimeoutSeconds { get; set; } = 60;


        public string Faction { get; set; } = "C_R";

        public string? DirPath { get; set; }

        //public string DirPath { get; set; } = @"D:\EcrApp\x64\Invoices";        
        //public string DirPath { get; set; } = @"D:\\ECR\\x64\\Invoices";
        //public string DirPath { get; set; } = @"c:\ecr";

        public string Ip { get; set; } = "192.168.1.50";
        public int Port { get; set; } = 6100;

        public string ServiceProvider { get; set; } = "alhamrani";
        public int ComPort { get; set; } = 5;

        public string TerminalId { get; set; } = "terminaID";
        public string CurrencyCode { get; set; } = "886";

        public string TillerUserName { get; set; } = "tillerUserName";
        public string TillerFullName { get; set; } = "fullName";
        public string MerchantId { get; set; } = "MID";
        public string StationName { get; set; } = "StName";

        public int AllowedPayments { get; set; } = 4;
        public int TypeOfPayment { get; set; } = 4;
        public int AllowedInput { get; set; } = 0;
        public int BankBkmId { get; set; } = 15;
    }
}
