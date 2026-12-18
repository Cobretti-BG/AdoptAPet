// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using AdoptAPet.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AdoptAPet.Web.Areas.Identity.Pages.Account.Manage
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public IndexModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public string Username { get; set; }

        [TempData]
        public string StatusMessage { get; set; }
        [BindProperty]

        public InputModel Input { get; set; }

        public class InputModel
        {
            [StringLength(50, ErrorMessage =
                "First name cannot exceed 50 characters.")]
            [Display(Name = "First name")]
            public string FirstName { get; set; }

            [StringLength(50, ErrorMessage =
                "Last name cannot exceed 50 characters.")]
            [Display(Name = "Last name")]
            public string LastName { get; set; }

            [Phone(ErrorMessage =
                "Please enter a valid phone number.")]
            [StringLength(30, ErrorMessage =
                "Phone number cannot exceed 30 characters.")]
            [Display(Name = "Phone number")]
            public string PhoneNumber { get; set; }
        }



        private async Task LoadAsync(ApplicationUser user)
        {
            var userName = await _userManager.GetUserNameAsync(user);
            var phoneNumber = await _userManager.GetPhoneNumberAsync(user);

            Username = userName;

            Input = new InputModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = phoneNumber
            };
        }


        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            await LoadAsync(user);
            return Page();
        }


        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    $"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            if (!ModelState.IsValid)
            {
                Username = await _userManager.GetUserNameAsync(user);
                return Page();
            }

            string firstName = string.IsNullOrWhiteSpace(Input.FirstName)
                ? null
                : Input.FirstName.Trim();

            string lastName = string.IsNullOrWhiteSpace(Input.LastName)
                ? null
                : Input.LastName.Trim();

            string phoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber)
                ? null
                : Input.PhoneNumber.Trim();

            bool namesChanged =
                user.FirstName != firstName ||
                user.LastName != lastName;

            string currentPhoneNumber =
                await _userManager.GetPhoneNumberAsync(user);

            bool phoneChanged = currentPhoneNumber != phoneNumber;

            if (namesChanged || phoneChanged)
            {
                user.FirstName = firstName;
                user.LastName = lastName;

                IdentityResult result;

                if (phoneChanged)
                {
                    result = await _userManager.SetPhoneNumberAsync(
                        user, phoneNumber);
                }
                else
                {
                    result = await _userManager.UpdateAsync(user);
                }

                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    Username = await _userManager.GetUserNameAsync(user);

                    return Page();
                }
            }

            await _signInManager.RefreshSignInAsync(user);

            StatusMessage = "Your profile has been updated successfully.";

            return RedirectToPage();
        }

    }
}
