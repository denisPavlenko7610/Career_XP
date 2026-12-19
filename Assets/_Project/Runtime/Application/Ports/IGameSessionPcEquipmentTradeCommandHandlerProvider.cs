namespace CareerXP
{
	public interface IGameSessionPcEquipmentTradeCommandHandlerProvider
	{
		bool TryGetHandler(out PcEquipmentTradeCommandHandler handler);
	}
}