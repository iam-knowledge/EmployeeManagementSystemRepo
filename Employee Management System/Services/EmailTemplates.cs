namespace Employee_Management_System.Services
{
    public static class EmailTemplates
    {
        public static string GetConfirmationEmailTemplate(string userName, string confirmationLink)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .button {{ display: inline-block; background: #4CAF50; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; font-weight: bold; margin: 20px 0; }}
        .footer {{ margin-top: 30px; padding-top: 20px; border-top: 1px solid #eee; color: #777; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>Welcome to Employee Management System</h1>
    </div>
    <div class='content'>
        <h2>Hello {userName}!</h2>
        <p>Thank you for registering with Employee Management System. To complete your registration and activate your account, please confirm your email address by clicking the button below:</p>
        
        <div style='text-align: center;'>
            <a href='{confirmationLink}' class='button'>Confirm Email Address</a>
        </div>
        
        <p>If the button doesn't work, you can also copy and paste this link into your browser:</p>
        <p style='background: #eee; padding: 10px; border-radius: 5px; word-break: break-all;'>{confirmationLink}</p>
        
        <p>This link will expire in 24 hours for security reasons.</p>
        
        <p>If you didn't create an account with us, please ignore this email.</p>
        
        <div class='footer'>
            <p>This is an automated message, please do not reply to this email.</p>
            <p>© {DateTime.Now.Year} Employee Management System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";
        }

        public static string GetPasswordResetEmailTemplate(string userName, string resetLink)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .button {{ display: inline-block; background: #f5576c; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; font-weight: bold; margin: 20px 0; }}
        .footer {{ margin-top: 30px; padding-top: 20px; border-top: 1px solid #eee; color: #777; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>Password Reset Request</h1>
    </div>
    <div class='content'>
        <h2>Hello {userName}!</h2>
        <p>We received a request to reset your password for your Employee Management System account.</p>
        <p>Click the button below to reset your password:</p>
        
        <div style='text-align: center;'>
            <a href='{resetLink}' class='button'>Reset Password</a>
        </div>
        
        <p>If the button doesn't work, copy and paste this link into your browser:</p>
        <p style='background: #eee; padding: 10px; border-radius: 5px; word-break: break-all;'>{resetLink}</p>
        
        <p><strong>Important:</strong> This password reset link is valid for 1 hour only.</p>
        
        <p>If you didn't request a password reset, please ignore this email or contact support if you have concerns.</p>
        
        <div class='footer'>
            <p>This is an automated message, please do not reply to this email.</p>
            <p>© {DateTime.Now.Year} Employee Management System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";
        }
    }
}