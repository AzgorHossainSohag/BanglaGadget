using BanglaGadget.Models.ViewModels;
using BanglaGadget.Models;
using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using BanglaGadget.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace BanglaGadget.Controllers
{
    [Authorize]
    public class DevicesController : Controller
    {

        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DevicesController> _logger;
        public DevicesController(ApplicationDbContext db, IWebHostEnvironment env, ILogger<DevicesController> logger)
        {
            _db = db; _env = env; _logger = logger;
        }
        public async Task<IActionResult> Index()
        {
            var devices = await _db.Devices.Include(d => d.Category).ToListAsync();
            return View(devices);
        }


        public async Task<IActionResult> Create()
        {
            await PopulateCategoriesDropDown();
            return View(new DeviceViewModel { ReleaseDate = DateTime.Today, Specs = new List<SpecViewModel>() });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DeviceViewModel vm)
        {
            vm.Specs = vm.Specs?.Where(s => !string.IsNullOrWhiteSpace(s.SpecName)).ToList() ?? new List<SpecViewModel>();
            if (!ModelState.IsValid)
            {
                LogModelState();        //if any error, log it
                await PopulateCategoriesDropDown(vm.CategoryId);
                return View(vm);
            }
            // validate picture file if uploaded
            if (vm.PictureFile != null && vm.PictureFile.Length > 0)
            {
                var (ok, err) = ValidatePictureFile(vm.PictureFile);
                if (!ok) { ModelState.AddModelError(nameof(vm.PictureFile), err); await PopulateCategoriesDropDown(vm.CategoryId); return View(vm); }
            }
            var device = new Device { DeviceName = vm.DeviceName, ReleaseDate = vm.ReleaseDate, Price = vm.Price, OnSale = vm.OnSale, CategoryId = vm.CategoryId };
            foreach (var s in vm.Specs) device.Specs.Add(new Spec { SpecName = s.SpecName, Value = s.Value });
            // Save upload picture
            if (vm.PictureFile != null && vm.PictureFile.Length > 0) device.Picture = await SavePictureFile(vm.PictureFile);
            _db.Devices.Add(device);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        private async Task PopulateCategoriesDropDown(object selected = null)
        {
            var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Categories = new SelectList(categories, "CategoryId", "Name", selected);
        }
        private (bool ok, string error) ValidatePictureFile(IFormFile file)
        {
            if (file == null) return (true, null);
            var permitted = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || !permitted.Contains(ext)) return (false, "Only image files (.jpg, .jpeg, .png, .gif) are allowed.");
            const long maxBytes = 2 * 1024 * 1024;
            if (file.Length > maxBytes) return (false, "Maximum file size is 2 MB.");
            return (true, null);
        }
        private async Task<string> SavePictureFile(IFormFile file)
        {
            var uploads = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            var ext = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploads, fileName);
            using var fs = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(fs);
            return fileName;
        }
        private void LogModelState()
        {
            var errors = ModelState.Where(x => x.Value.Errors.Any())
                .Select(x => new { Key = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage).ToArray() })
                .ToList();
            if (errors.Any())
            {
                _logger.LogWarning("ModelState errors: {@Errors}", errors);
                foreach (var e in errors) System.Diagnostics.Debug.WriteLine($"{e.Key}: {string.Join(", ", e.Errors)}");
            }
        }


        // GET: Devices/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var device = await _db.Devices
                .Include(d => d.Specs)
                .FirstOrDefaultAsync(d => d.DeviceId == id);

            if (device == null) return NotFound();

            var vm = new DeviceViewModel
            {
                DeviceId = device.DeviceId,
                DeviceName = device.DeviceName,
                ReleaseDate = device.ReleaseDate,
                Price = device.Price,
                OnSale = device.OnSale,
                CategoryId = device.CategoryId,
                Picture = device.Picture,
                Specs = device.Specs.Select(s => new SpecViewModel
                {
                    SpecId = s.SpecId,
                    SpecName = s.SpecName,
                    Value = s.Value
                }).ToList()
            };

            await PopulateCategoriesDropDown(vm.CategoryId);
            return View(vm);
        }

        // POST: Devices/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, DeviceViewModel vm)
        {
            if (id != vm.DeviceId) return NotFound();

            vm.Specs = vm.Specs?.Where(s => !string.IsNullOrWhiteSpace(s.SpecName)).ToList() ?? new List<SpecViewModel>();

            if (!ModelState.IsValid)
            {
                LogModelState();
                await PopulateCategoriesDropDown(vm.CategoryId);
                return View(vm);
            }

            var device = await _db.Devices
                .Include(d => d.Specs)
                .FirstOrDefaultAsync(d => d.DeviceId == id);

            if (device == null) return NotFound();

            // Update main device properties
            device.DeviceName = vm.DeviceName;
            device.ReleaseDate = vm.ReleaseDate;
            device.Price = vm.Price;
            device.OnSale = vm.OnSale;
            device.CategoryId = vm.CategoryId;

            // Handle picture upload
            if (vm.PictureFile != null && vm.PictureFile.Length > 0)
            {
                // Delete old picture if exists
                if (!string.IsNullOrEmpty(device.Picture))
                {
                    var oldPath = Path.Combine(_env.WebRootPath, "uploads", device.Picture);
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                device.Picture = await SavePictureFile(vm.PictureFile);
            }

            // Update Specs
            // Remove deleted specs
            var existingSpecIds = vm.Specs.Select(s => s.SpecId).ToList();
            var specsToRemove = device.Specs.Where(s => !existingSpecIds.Contains(s.SpecId)).ToList();
            _db.Specs.RemoveRange(specsToRemove);

            // Update existing and add new specs
            foreach (var specVm in vm.Specs)
            {
                if (specVm.SpecId > 0)
                {
                    // existing spec
                    var existingSpec = device.Specs.FirstOrDefault(s => s.SpecId == specVm.SpecId);
                    if (existingSpec != null)
                    {
                        existingSpec.SpecName = specVm.SpecName;
                        existingSpec.Value = specVm.Value;
                    }
                }
                else
                {
                    // new spec
                    device.Specs.Add(new Spec
                    {
                        SpecName = specVm.SpecName,
                        Value = specVm.Value
                    });
                }
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }






        // GET: Devices/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var device = await _db.Devices
                .Include(d => d.Category)
                .Include(d => d.Specs)
                .FirstOrDefaultAsync(d => d.DeviceId == id);

            if (device == null) return NotFound();

            return View(device);
        }




        // GET: Devices/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var device = await _db.Devices
                .Include(d => d.Category)
                .Include(d => d.Specs)
                .FirstOrDefaultAsync(d => d.DeviceId == id);

            if (device == null) return NotFound();

            return View(device); // show confirmation page
        }

        // POST: Devices/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var device = await _db.Devices
                .Include(d => d.Specs)
                .FirstOrDefaultAsync(d => d.DeviceId == id);

            if (device == null) return NotFound();

            // delete picture file if exists
            if (!string.IsNullOrEmpty(device.Picture))
            {
                var filePath = Path.Combine(_env.WebRootPath, "uploads", device.Picture);
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }

            // delete the device (Specs will be removed automatically if cascade delete is enabled)
            _db.Devices.Remove(device);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
