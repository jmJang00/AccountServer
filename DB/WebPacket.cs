using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class CreateAccountPacketReq
{
	public string AccountName { get; set; }
	public string Password { get; set; }
	public string Nickname { get; set; }
}

public enum CreateAccountError
{
    Success,
    DuplicateAccountName,
    DuplicateAccountNickName,
}

public class CreateAccountPacketRes
{
	public int ErrorCode { get; set; }
}

public class LoginAccountPacketReq
{
	public string AccountName { get; set; }
	public string Password { get; set; }
}

public class ServerInfo
{
	public string Ip { get; set; }
	public int Port { get; set; }
}

public class LoginAccountPacketRes
{
	public bool LoginOk { get; set; }
	public string SessionKey { get; set; }
	public ServerInfo ServerInfo { get; set; }
}