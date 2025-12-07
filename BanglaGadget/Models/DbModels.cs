using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace BanglaGadget.Models
{
    public class Category
    {
        public int CategoryId { get; set; }
        [Required, StringLength(50)]
        public string Name { get; set; }
        public ICollection<Device> Devices { get; set; } = new List<Device>();
    }

    public class Device
    {
        public int DeviceId { get; set; }
        [Required, StringLength(50)]
        public string DeviceName { get; set; }
        [Required, Column(TypeName = "date")]
        public DateTime ReleaseDate { get; set; }
        [Required, Column(TypeName = "Money")]
        public decimal Price { get; set; }
        public bool OnSale { get; set; }
        public string Picture { get; set; }
        [ForeignKey("Category")]
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        public ICollection<Spec> Specs { get; set; } = new List<Spec>();
    }

    public class Spec
    {
        public int SpecId { get; set; }
        [Required, StringLength(50)]
        public string SpecName { get; set; }
        [Required, StringLength(200)]
        public string Value { get; set; }
        [ForeignKey("Device")]
        public int DeviceId { get; set; }
        public Device Device { get; set; }
    }
}
