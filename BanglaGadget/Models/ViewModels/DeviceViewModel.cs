using System.ComponentModel.DataAnnotations;

namespace BanglaGadget.Models.ViewModels
{
    public class DeviceViewModel
    {
        public int DeviceId { get; set; }

        [Required, StringLength(50)]
        public string DeviceName { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime ReleaseDate { get; set; }

        [Required]
        public decimal Price { get; set; }

        public bool OnSale { get; set; }

        // store uploaded filename
        public string? Picture { get; set; }

        // upload file (optional)
        public IFormFile? PictureFile { get; set; }

        [Required]
        public int CategoryId { get; set; }

        public List<SpecViewModel> Specs { get; set; } = new List<SpecViewModel>();
    }
}
