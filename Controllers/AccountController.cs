using System;
using System.Linq;
using System.Threading.Tasks;
using AccountServer.DB;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using StackExchange.Redis;
using System.Security.Cryptography;

namespace AccountServer.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class AccountController : ControllerBase
	{
		AppDbContext _context;
		private readonly IDatabase _redis;

		public AccountController(AppDbContext context, IConnectionMultiplexer connection)
		{
			_context = context;
			_redis = connection.GetDatabase();
		}

		[HttpPost]
		[Route("create")]
		public async Task<CreateAccountPacketRes> CreateAccount([FromBody] CreateAccountPacketReq req)
		{
			CreateAccountPacketRes res = new CreateAccountPacketRes();

            if (string.IsNullOrEmpty(req.Nickname))
            {
                req.Nickname = "User" + RandomNumberGenerator.GetInt32(99999);
            }

            bool accountExists = await _context.Accounts
                .AsNoTracking()
                .AnyAsync(a => a.AccountName == req.AccountName);

            if (accountExists)
            {
                res.ErrorCode = (int)CreateAccountError.DuplicateAccountName;
                return res;
            }

            bool nicknameExists = await _context.Accounts
                .AsNoTracking()
                .AnyAsync(a => a.NickName == req.Nickname);

            if (nicknameExists)
            {
                res.ErrorCode = (int)CreateAccountError.DuplicateAccountNickName;
                return res;
            }

            byte[] salt = RandomNumberGenerator.GetBytes(16);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password: req.Password,
                salt: salt,
                iterations: 100000,
                hashAlgorithm: HashAlgorithmName.SHA256,
                outputLength: 32);

            _context.Accounts.Add(new AccountDb()
            {
                AccountName = req.AccountName,
                NickName = req.Nickname,
                PasswordHash = hash,
                PasswordSalt = salt,
                PasswordIterations = 100000
            });

            try
            {
                await _context.SaveChangesAsync();
                res.ErrorCode = (int)CreateAccountError.Success;
            }
            catch
            {
                res.ErrorCode = (int)CreateAccountError.DuplicateAccountName;
            }

			return res;
		}

		[HttpPost]
		[Route("login")]
		public async Task<LoginAccountPacketRes> LoginAccount([FromBody] LoginAccountPacketReq req)
		{
			LoginAccountPacketRes res = new LoginAccountPacketRes();

			AccountDb account = await _context.Accounts
                        .AsNoTracking()
                        .Where(a => a.AccountName == req.AccountName)
                        .FirstOrDefaultAsync();

            if (account == null)
			{
				res.LoginOk = false;
				return res;
			}

            byte[] inputHash = Rfc2898DeriveBytes.Pbkdf2(
                req.Password,
                account.PasswordSalt,
                account.PasswordIterations,
                HashAlgorithmName.SHA256,
                32);

            bool ok = CryptographicOperations.FixedTimeEquals(inputHash, account.PasswordHash);
			if (!ok)
			{
				res.LoginOk = false;
				return res;
			}

            res.LoginOk = true;

            byte[] buffer = new byte[32];
			RandomNumberGenerator.Fill(buffer);
			string sessionKey = BitConverter.ToString(buffer).Replace("-", "");

            await _redis.StringSetAsync(
				$"GameSession:{sessionKey}", account.AccountDbId, TimeSpan.FromMinutes(1));

            await _redis.StringSetAsync(
				$"ChatSession:{sessionKey}", account.AccountDbId, TimeSpan.FromMinutes(1));

            res.SessionKey = sessionKey;
            res.ServerInfo = new ServerInfo() 
			{ 
				Ip = "127.0.0.1", 
				Port = 6000 
			};

			return res;
		}
	}
}
