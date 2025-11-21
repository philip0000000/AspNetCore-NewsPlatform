// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace AFHP_NewsSite.Areas.Identity.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;

        public ForgotPasswordModel(UserManager<ApplicationUser> userManager, IEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            public string Email { get; set; }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(Input.Email);
                if (user == null || !(await _userManager.IsEmailConfirmedAsync(user)))
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    return RedirectToPage("./ForgotPasswordConfirmation");
                }

                // For more information on how to enable account confirmation and password reset please
                // visit https://go.microsoft.com/fwlink/?LinkID=532713
                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                var callbackUrl = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { area = "Identity", code },
                    protocol: Request.Scheme);

                //await _emailSender.SendEmailAsync(
                //    Input.Email,
                //    "Reset Password",
                //    $"Please reset your password by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");
                await _emailSender.SendEmailAsync(
    Input.Email,
    "Reset Your AFHP News Password",
    $@"
        <div style='text-align:center; margin-bottom:20px;'>
            <a href='https://afhpnewssite.azurewebsites.net/'>
                <img src='https://afhpnewssite.azurewebsites.net/context/images/screenshot%202025-10-15%20103611.png' 
                     alt='AFHP News Logo' 
                     style='max-width:150px; height:auto;' />
            </a>
        </div>

        <h2 style='color:#0078d4; text-align:center;'>🔑 Reset Your Password</h2>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            Hi <strong>{Input.Email}</strong>,
        </p>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            We received a request to reset your password. To proceed, please click the button below:
        </p>

        <div style='text-align:center; margin:20px 0;'>
            <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'
               style='background-color:#00c380; color:#fff; padding:10px 20px; 
                      text-decoration:none; border-radius:6px; font-weight:bold;'>
                Reset Password
            </a>
        </div>

        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:13px; color:#555;'>
            If you did not request this change, you can safely ignore this email.
        </p>

        <p style='margin-top:20px;'><strong><em>Warm regards,<br/>The AFHP News Team</em></strong></p>
    ");

                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            return Page();
        }
    }
}
