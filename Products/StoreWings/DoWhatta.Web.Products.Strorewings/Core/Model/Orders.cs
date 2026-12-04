using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.StoreWings.Core.Model
{
    public partial class Orders
    {
        public Orders()
        {
            OrderItems = new List<OrderItems>();
        }
        public int OrderId { get; set; }
        public int RestaurantID { get; set; }
        public int UserId { get; set; }
        public string Address { get; set; }
        public string InoviceNo { get; set; }
        public int? OfferId { get; set; }
        public string Created { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string Modified { get; set; }
        public int ItemCount { get; set; }
        public double Amount { get; set; }
        public string OrderType { get; set; }
        public long OrderStatus { get; set; }
        public long? PaymentMode { get; set; }
        public long PaymentStatus { get; set; }
        public virtual List<OrderItems> OrderItems { get; set; }
    }


    public enum OrderStatus
    {
        Pending = 0,
        Delivered = 1,
        Cancelled = 2
    }
    public enum PaymentMode
    {
        COD = 0,
        Card = 1,
        Online = 2,
        Cash = 3
    }
    public enum PaymentStatus
    {
        Pending = 0,
        Success = 1,
        Failed = 2
    }

    public class EnumModel
    {
        public int Value { get; set; }
        public string Name { get; set; }
    }

    public partial class OrderItems
    {
        public int OrderItemId { get; set; }
        public int OrderId { get; set; }
        public string MenuId { get; set; }
        public string DishId { get; set; }
        public string Name { get; set; }
        public double SoldPriceofDish { get; set; }
        public long Quantity { get; set; }
        public string Message { get; set; }        
        public virtual Menu Menu { get; set; }
        public virtual Orders Order { get; set; }
    }


    public  class OrderType
    {
        public long OrderTypeId { get; set; }
        public string Name { get; set; }
        public long IsActive { get; set; }
    }

    public class DeliveryPartner
    {
        public long DeliveryPartnerID { get; set; }
        public string PartnerName { get; set; }
        public long OfferId { get; set; }
        public long RatePercentage { get; set; }
        public string IsActive { get; set; }

    }


    public class InvoiceDetail
    {
        public InvoiceDetail()
        {
            RestaurantInfo = new RestaurantInfo();
            CurrentOrder = new Orders();
            Orderitemlist = new List<OrderItems>();
            Address = new Address();
        }
        public Restaurant RestaurantInfo { get; set; }
        public Orders CurrentOrder { get; set; }
        public List<OrderItems> Orderitemlist { get; set; }
        public Address Address { get; set; }
    }

    public class Inventory
    {
        public int InventoryID { get; set; }
        public string Name { get; set; }
        public int Count { get; set; }
        public int Status { get; set; }
    }


    public class InventoryFormula
    {
        public int InventoryFormulaID { get; set; }
        public string FormulaName { get; set; }
        public int InventoryID { get; set; }
        public string DishID { get; set; }
        public string  MenuID { get; set; }
        public int Quanty { get; set; }
        public int Active { get; set; }
    }
}

