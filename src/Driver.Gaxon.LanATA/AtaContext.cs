using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Driver.Gaxon.LanATA.Model;
using Newtonsoft.Json;

namespace Driver.Gaxon.LanATA;

public class AtaContext
{
	private AtaContextOptions options;

	private ClientWebSocket client;

	private CancellationTokenSource cts;

	private byte[] buffer = new byte[1048576];

	private ModelFactory modelFactory = new ModelFactory();

	private List<AtaChannel> channelList = new List<AtaChannel>();

	public bool Connected { get; private set; }

	public event EventHandler<Exception> Disconnected;

	public event EventHandler<string> CommandSending;

	public event EventHandler<string> CommandSended;

	public event EventHandler<AtaMessageReceivedEventArgs> MessageReceived;

	public event EventHandler<EvtStatus> EvtStatus;

	public event EventHandler<EvtDtmf> EvtDtmf;

	public event EventHandler<EvtBusytone> EvtBusytone;

	public event EventHandler<EvtPlayFinish> EvtPlayFinish;

	public event EventHandler<EvtPlayTimeout> EvtPlayTimeout;

	public event EventHandler<EvtUnknown> EvtUnknown;

	public AtaContext(AtaContextOptions options)
	{
		this.options = options;
	}

	public AtaChannel GetChannel(string channelId)
	{
		return GetChannels().FirstOrDefault((AtaChannel t) => t.Id == channelId);
	}

	public AtaChannel[] GetChannels()
	{
		lock (channelList)
		{
			return channelList.ToArray();
		}
	}

	public async Task ConnectAsync()
	{
		cts?.Cancel();
		cts = null;
		cts = new CancellationTokenSource();
		client = new ClientWebSocket();
		if (options.KeepAliveInterval.HasValue)
		{
			client.Options.KeepAliveInterval = options.KeepAliveInterval.Value;
		}
		Task task = client.ConnectAsync(new Uri(options.Url), cts.Token);
		if (!options.ConnectTimeout.HasValue)
		{
			await task.ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			task.Wait(options.ConnectTimeout.Value);
		}
		if (client.State != WebSocketState.Open)
		{
			throw new TimeoutException();
		}
		beginRead(client, cts.Token);
		CmdGetTotalChannelsResponse cmdGetTotalChannelsResponse = await CmdGetTotalChannels(10000L).ConfigureAwait(continueOnCapturedContext: false);
		lock (channelList)
		{
			channelList.Clear();
			for (int i = 0; i < cmdGetTotalChannelsResponse.GetChannelsCount(); i++)
			{
				channelList.Add(new AtaChannel
				{
					Id = i.ToString(),
					Status = AtaChannelStatus.Init
				});
			}
		}
		AtaChannel[] channels = GetChannels();
		foreach (AtaChannel channel in channels)
		{
			channel.Status = (await CmdGetStatus(channel.Id, 10000L).ConfigureAwait(continueOnCapturedContext: false)).GetStatus();
		}
		onConnected();
	}

	public void Disconnect()
	{
		onDisconnected(new TaskCanceledException());
	}

	private void onConnected()
	{
		Connected = true;
	}

	private void onDisconnected(Exception exception)
	{
		Connected = false;
		cts?.Cancel();
		cts = null;
		client?.Dispose();
		client = null;
		this.Disconnected?.Invoke(this, exception);
	}

	private void handleReadLine(string line)
	{
		AtaMessage ataMessage = modelFactory.Parse(line);
		this.MessageReceived?.Invoke(this, new AtaMessageReceivedEventArgs
		{
			Message = ataMessage,
			RawData = line
		});
		if (ataMessage is EvtUnknown)
		{
			this.EvtUnknown?.Invoke(this, (EvtUnknown)ataMessage);
		}
		else if (ataMessage is EvtBusytone)
		{
			this.EvtBusytone?.Invoke(this, (EvtBusytone)ataMessage);
		}
		else if (ataMessage is EvtStatus)
		{
			EvtStatus evtStatus = (EvtStatus)ataMessage;
			AtaChannel channel = GetChannel(evtStatus.channel);
			if (channel != null)
			{
				channel.Status = evtStatus.GetStatus();
			}
			this.EvtStatus?.Invoke(this, evtStatus);
		}
		else if (ataMessage is EvtDtmf)
		{
			EvtDtmf evtDtmf = (EvtDtmf)ataMessage;
			AtaChannel channel2 = GetChannel(evtDtmf.channel);
			if (channel2 != null)
			{
				channel2.Dtmf = evtDtmf.result;
			}
			this.EvtDtmf?.Invoke(this, evtDtmf);
		}
		else if (ataMessage is EvtPlayFinish)
		{
			EvtPlayFinish evtPlayFinish = (EvtPlayFinish)ataMessage;
			AtaChannel channel3 = GetChannel(evtPlayFinish.channel);
			if (channel3 != null)
			{
				channel3.PlayStatus = AtaPlayStatus.PlayFinish;
			}
			this.EvtPlayFinish?.Invoke(this, evtPlayFinish);
		}
		else if (ataMessage is EvtPlayTimeout)
		{
			EvtPlayTimeout evtPlayTimeout = (EvtPlayTimeout)ataMessage;
			AtaChannel channel4 = GetChannel(evtPlayTimeout.channel);
			if (channel4 != null)
			{
				channel4.PlayStatus = AtaPlayStatus.Timeout;
			}
			this.EvtPlayTimeout?.Invoke(this, evtPlayTimeout);
		}
	}

	private async void beginRead(ClientWebSocket client, CancellationToken token)
	{
		if (token.IsCancellationRequested)
		{
			return;
		}
		try
		{
			WebSocketReceiveResult webSocketReceiveResult = await client.ReceiveAsync(new ArraySegment<byte>(buffer, 0, buffer.Length), token).ConfigureAwait(continueOnCapturedContext: false);
			if (webSocketReceiveResult.CloseStatus.HasValue)
			{
				throw new IOException($"CloseStatus: {webSocketReceiveResult.CloseStatus}, CloseStatusDescription:{webSocketReceiveResult.CloseStatusDescription}");
			}
			string line = Encoding.Default.GetString(buffer, 0, webSocketReceiveResult.Count);
			handleReadLine(line);
			beginRead(client, token);
		}
		catch (TaskCanceledException)
		{
		}
		catch (Exception exception)
		{
			onDisconnected(exception);
		}
	}

	public async Task SendCmd(AtaCmdRequest request)
	{
		await SendCmd(JsonConvert.SerializeObject((object)request)).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task SendCmd(string request)
	{
		this.CommandSending?.Invoke(this, request);
		byte[] bytes = Encoding.Default.GetBytes(request);
		await client.SendAsync(new ArraySegment<byte>(bytes, 0, bytes.Length), WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		this.CommandSended?.Invoke(this, request);
	}

	private async Task<TCmdResponse> waitForAtaMessageAfterTask<TCmdResponse>(Task task, long waitTimeout = 10000L) where TCmdResponse : AtaCmdResponse
	{
		TCmdResponse response = null;
		bool isCmdInvalid = false;
		string cmd = typeof(TCmdResponse).GetCustomAttribute<AtaMessageAttribute>().Id;
		EventHandler<AtaMessageReceivedEventArgs> handler = delegate(object sender, AtaMessageReceivedEventArgs e)
		{
			AtaMessage message = e.Message;
			if ("cmd_invalid" == message.msg)
			{
				isCmdInvalid = true;
			}
			if (!(cmd != message.msg))
			{
				response = JsonConvert.DeserializeObject<TCmdResponse>(e.RawData);
			}
		};
		MessageReceived += handler;
		Stopwatch stopwatch = new Stopwatch();
		stopwatch.Start();
		try
		{
			await task.ConfigureAwait(continueOnCapturedContext: false);
			while (response == null)
			{
				await Task.Delay(100).ConfigureAwait(continueOnCapturedContext: false);
				if (isCmdInvalid)
				{
					throw new IOException("cmd_invalid");
				}
				if (stopwatch.ElapsedMilliseconds > waitTimeout)
				{
					throw new TimeoutException();
				}
			}
			return response;
		}
		catch
		{
			throw;
		}
		finally
		{
			stopwatch.Stop();
			MessageReceived -= handler;
		}
	}

	public async Task<TCmdResponse> SendCmd<TCmdResponse>(AtaCmdRequest request, long waitTimeout = 10000L) where TCmdResponse : AtaCmdResponse
	{
		Task task = SendCmd(request);
		TCmdResponse val = await waitForAtaMessageAfterTask<TCmdResponse>(task, 10000L).ConfigureAwait(continueOnCapturedContext: false);
		if (!val.IsSuccess())
		{
			throw new IOException("msg:" + val.msg + ",result:" + val.result);
		}
		return val;
	}

	public async Task<CmdDialResponse> CmdDial(string channelId, string phoneNumber, long waitTimeout = 10000L)
	{
		return await SendCmd<CmdDialResponse>(new AtaCmdRequest("cmd_dial", channelId, phoneNumber), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdGetNetworkCfgResponse> CmdGetNetworkCfg(long waitTimeout = 10000L)
	{
		return await SendCmd<CmdGetNetworkCfgResponse>(new AtaCmdRequest("cmd_get_networkcfg"), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdGetStatusResponse> CmdGetStatus(string channelId, long waitTimeout = 10000L)
	{
		return await SendCmd<CmdGetStatusResponse>(new AtaCmdRequest("cmd_get_status", channelId), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdGetTotalChannelsResponse> CmdGetTotalChannels(long waitTimeout = 10000L)
	{
		return await SendCmd<CmdGetTotalChannelsResponse>(new AtaCmdRequest("cmd_get_totalchannels"), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdOffhookResponse> CmdOffhook(string channelId, long waitTimeout = 10000L)
	{
		return await SendCmd<CmdOffhookResponse>(new AtaCmdRequest("cmd_offhook", channelId), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdOnhookResponse> CmdOnhook(string channelId, long waitTimeout = 10000L)
	{
		return await SendCmd<CmdOnhookResponse>(new AtaCmdRequest("cmd_onhook", channelId), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdPlayResponse> CmdPlay(string channelId, string fileId, int playTimes, long waitTimeout = 10000L)
	{
		AtaCmdRequest ataCmdRequest = new AtaCmdRequest("cmd_play", channelId, playTimes.ToString());
		ataCmdRequest.Add("id", fileId);
		CmdPlayResponse obj = await SendCmd<CmdPlayResponse>(ataCmdRequest, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
		if (obj.IsSuccess())
		{
			AtaChannel channel = GetChannel(channelId);
			if (channel != null)
			{
				channel.PlayStatus = AtaPlayStatus.Playing;
			}
		}
		return obj;
	}

	public async Task<CmdPlayTxtResponse> CmdPlayTxt(string channelId, string fileId, int playTimes, long waitTimeout = 10000L)
	{
		AtaCmdRequest ataCmdRequest = new AtaCmdRequest("cmd_play_txt", channelId, playTimes.ToString());
		ataCmdRequest.Add("id", fileId);
		var obj = await SendCmd<CmdPlayTxtResponse>(ataCmdRequest, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
		if (obj.IsSuccess())
		{
			AtaChannel channel = GetChannel(channelId);
			if (channel != null)
			{
				channel.PlayStatus = AtaPlayStatus.Playing;
			}
		}
		return obj;
	}

	public async Task<CmdSetUploadPcmTypeResponse> CmdSetUploadPcmType(long waitTimeout = 10000L)
	{
		AtaCmdRequest ataCmdRequest = new AtaCmdRequest("cmd_set_upload_pcm_type");
		return await SendCmd<CmdSetUploadPcmTypeResponse>(ataCmdRequest, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdSetUploadTxtTypeResponse> CmdSetUploadTxtType(long waitTimeout = 10000L)
	{
		AtaCmdRequest ataCmdRequest = new AtaCmdRequest("cmd_set_upload_txt_type");
		return await SendCmd<CmdSetUploadTxtTypeResponse>(ataCmdRequest, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdSetFileidResponse> CmdSetFileId(string fileId, long waitTimeout = 10000L)
	{
		AtaCmdRequest ataCmdRequest = new AtaCmdRequest("cmd_set_fileid");
		ataCmdRequest.Add("id", fileId);
		return await SendCmd<CmdSetFileidResponse>(ataCmdRequest, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdSetNetworkCfgResponse> CmdSetNetworkCfg(ModelNetworkCfg model, long waitTimeout = 10000L)
	{
		AtaCmdRequest ataCmdRequest = new AtaCmdRequest("cmd_set_networkcfg");
		ataCmdRequest.Add("ip", model.ip);
		ataCmdRequest.Add("gateway", model.gateway);
		ataCmdRequest.Add("mask", model.mask);
		ataCmdRequest.Add("mac", model.mac);
		ataCmdRequest.Add("dns", model.dns);
		return await SendCmd<CmdSetNetworkCfgResponse>(ataCmdRequest, waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdSetRebootResponse> CmdSetReboot(long waitTimeout = 10000L)
	{
		return await SendCmd<CmdSetRebootResponse>(new AtaCmdRequest("cmd_set_reboot"), waitTimeout).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<CmdUploadFileResponse> UploadFile(byte[] buffer, long waitTimeout = 10000L)
	{
		Task task = client.SendAsync(new ArraySegment<byte>(buffer, 0, buffer.Length), WebSocketMessageType.Binary, endOfMessage: true, CancellationToken.None);
		CmdUploadFileResponse cmdUploadFileResponse = await waitForAtaMessageAfterTask<CmdUploadFileResponse>(task, 10000L).ConfigureAwait(continueOnCapturedContext: false);
		if (!cmdUploadFileResponse.IsSuccess())
		{
			throw new IOException("msg:" + cmdUploadFileResponse.msg + ",result:" + cmdUploadFileResponse.result);
		}
		return cmdUploadFileResponse;
	}
}
