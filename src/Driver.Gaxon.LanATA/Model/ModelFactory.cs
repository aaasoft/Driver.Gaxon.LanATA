using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;

namespace Driver.Gaxon.LanATA.Model;

public class ModelFactory
{
	private Dictionary<string, Type> typeDict = new Dictionary<string, Type>();

	public ModelFactory()
	{
		Type[] types = typeof(ModelFactory).Assembly.GetTypes();
		foreach (Type type in types)
		{
			AtaMessageAttribute customAttribute = type.GetCustomAttribute<AtaMessageAttribute>();
			if (customAttribute != null)
			{
				typeDict[customAttribute.Id] = type;
			}
		}
	}

	public AtaMessage Parse(string line)
	{
		AtaEvent ataEvent = JsonConvert.DeserializeObject<AtaEvent>(line);
		if (!typeDict.ContainsKey(ataEvent.msg))
		{
			return JsonConvert.DeserializeObject<EvtUnknown>(line);
		}
		Type type = typeDict[ataEvent.msg];
		return (AtaMessage)JsonConvert.DeserializeObject(line, type);
	}
}
