using System;

namespace Driver.Gaxon.LanATA;

[AttributeUsage(AttributeTargets.Class)]
public class AtaMessageAttribute : Attribute
{
	public string Id { get; set; }

	public AtaMessageAttribute(string id)
	{
		Id = id;
	}
}
