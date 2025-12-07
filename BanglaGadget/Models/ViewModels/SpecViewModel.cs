using System.ComponentModel.DataAnnotations;

namespace BanglaGadget.Models.ViewModels
{
    public class SpecViewModel
    {
        public int SpecId { get; set; }
        [Required, StringLength(50)]
        public string SpecName { get; set; }
        [Required, StringLength(200)]
        public string Value { get; set; }
    }
}
