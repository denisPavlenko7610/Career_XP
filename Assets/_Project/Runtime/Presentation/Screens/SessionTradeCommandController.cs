using System;
using System.Threading;
using System.Threading.Tasks;
using RD.Localization;
using RD.Notifications;

namespace CareerXP.Presentation
{
	public sealed class SessionTradeCommandController
	{
		private readonly GameSession _session;
		private readonly AutoSaveCommandService _autoSave;
		private readonly SessionActivityGate _gate;
		private readonly SessionCommandRunner _runner;
		private readonly NotificationCenter _notifications;
		private readonly ILocalizationService _localization;
		private readonly IGameSessionCommandHandlerProvider<PromotionCommandHandler> _promotionHandlers;
		private readonly IGameSessionCommandHandlerProvider<PcEquipmentTradeCommandHandler> _equipmentTradeHandlers;
		private readonly IGameSessionCommandHandlerProvider<SoftwarePurchaseCommandHandler> _softwarePurchaseHandlers;
		private readonly IGameSessionCommandHandlerProvider<GoodsPurchaseCommandHandler> _goodsPurchaseHandlers;
		private readonly IGameSessionCommandHandlerProvider<TournamentPlayCommandHandler> _tournamentPlayHandlers;
		private readonly IGameSessionCommandHandlerProvider<HousingChangeCommandHandler> _housingChangeHandlers;
		private readonly IGameSessionCommandHandlerProvider<HousingPurchaseCommandHandler> _housingPurchaseHandlers;
		private readonly IGameSessionCommandHandlerProvider<HousingSaleCommandHandler> _housingSaleHandlers;
		private readonly IGameSessionCommandHandlerProvider<TransportTradeCommandHandler> _transportTradeHandlers;
		private readonly IGameSessionCommandHandlerProvider<BusinessPurchaseCommandHandler> _businessPurchaseHandlers;
		private readonly IGameSessionCommandHandlerProvider<BusinessUpgradeCommandHandler> _businessUpgradeHandlers;
		private readonly IGameSessionCommandHandlerProvider<BankTransferCommandHandler> _bankTransferHandlers;
		private readonly IGameSessionCommandHandlerProvider<WorldChoiceCommandHandler> _worldChoiceHandlers;
		private SessionShellView _view;
		private bool _equipmentPurchaseBusy;
		private bool _softwarePurchaseBusy;
		private bool _goodsPurchaseBusy;
		private bool _promotionCommandBusy;
		private bool _tournamentCommandBusy;
		private bool _propertyCommandBusy;
		private bool _businessCommandBusy;
		private bool _bankCommandBusy;
		private bool _worldChoiceBusy;

		public SessionTradeCommandController(
			GameSession session,
			AutoSaveCommandService autoSave,
			SessionActivityGate gate,
			SessionCommandRunner runner,
			NotificationCenter notifications,
			ILocalizationService localization,
			IGameSessionCommandHandlerProvider<PromotionCommandHandler> promotionHandlers,
			IGameSessionCommandHandlerProvider<PcEquipmentTradeCommandHandler> equipmentTradeHandlers,
			IGameSessionCommandHandlerProvider<SoftwarePurchaseCommandHandler> softwarePurchaseHandlers,
			IGameSessionCommandHandlerProvider<GoodsPurchaseCommandHandler> goodsPurchaseHandlers,
			IGameSessionCommandHandlerProvider<TournamentPlayCommandHandler> tournamentPlayHandlers,
			IGameSessionCommandHandlerProvider<HousingChangeCommandHandler> housingChangeHandlers,
			IGameSessionCommandHandlerProvider<HousingPurchaseCommandHandler> housingPurchaseHandlers,
			IGameSessionCommandHandlerProvider<HousingSaleCommandHandler> housingSaleHandlers,
			IGameSessionCommandHandlerProvider<TransportTradeCommandHandler> transportTradeHandlers,
			IGameSessionCommandHandlerProvider<BusinessPurchaseCommandHandler> businessPurchaseHandlers,
			IGameSessionCommandHandlerProvider<BusinessUpgradeCommandHandler> businessUpgradeHandlers,
			IGameSessionCommandHandlerProvider<BankTransferCommandHandler> bankTransferHandlers,
			IGameSessionCommandHandlerProvider<WorldChoiceCommandHandler> worldChoiceHandlers
		)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_autoSave = autoSave ?? throw new ArgumentNullException(nameof(autoSave));
			_gate = gate ?? throw new ArgumentNullException(nameof(gate));
			_runner = runner ?? throw new ArgumentNullException(nameof(runner));
			_notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_promotionHandlers = promotionHandlers ?? throw new ArgumentNullException(nameof(promotionHandlers));
			_equipmentTradeHandlers = equipmentTradeHandlers ?? throw new ArgumentNullException(nameof(equipmentTradeHandlers));
			_softwarePurchaseHandlers = softwarePurchaseHandlers ?? throw new ArgumentNullException(nameof(softwarePurchaseHandlers));
			_goodsPurchaseHandlers = goodsPurchaseHandlers ?? throw new ArgumentNullException(nameof(goodsPurchaseHandlers));
			_tournamentPlayHandlers = tournamentPlayHandlers ?? throw new ArgumentNullException(nameof(tournamentPlayHandlers));
			_housingChangeHandlers = housingChangeHandlers ?? throw new ArgumentNullException(nameof(housingChangeHandlers));
			_housingPurchaseHandlers = housingPurchaseHandlers ?? throw new ArgumentNullException(nameof(housingPurchaseHandlers));
			_housingSaleHandlers = housingSaleHandlers ?? throw new ArgumentNullException(nameof(housingSaleHandlers));
			_transportTradeHandlers = transportTradeHandlers ?? throw new ArgumentNullException(nameof(transportTradeHandlers));
			_businessPurchaseHandlers = businessPurchaseHandlers ?? throw new ArgumentNullException(nameof(businessPurchaseHandlers));
			_businessUpgradeHandlers = businessUpgradeHandlers ?? throw new ArgumentNullException(nameof(businessUpgradeHandlers));
			_bankTransferHandlers = bankTransferHandlers ?? throw new ArgumentNullException(nameof(bankTransferHandlers));
			_worldChoiceHandlers = worldChoiceHandlers ?? throw new ArgumentNullException(nameof(worldChoiceHandlers));
		}

		public void Attach(SessionShellView view)
		{
			if (_view != null)
			{
				throw new InvalidOperationException("Trade commands are already attached to a view");
			}

			_view = view ?? throw new ArgumentNullException(nameof(view));
			_view.Commands.PromotionSubmitted += OnPromotionSubmitted;
			_view.Commands.EquipmentPurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			_view.Commands.SoftwarePurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_view.Commands.GoodsPurchaseSubmitted += OnGoodsPurchaseSubmitted;
			_view.Commands.TournamentPlaySubmitted += OnTournamentPlaySubmitted;
			_view.Commands.PropertyActionSubmitted += OnPropertyActionSubmitted;
			_view.Commands.BusinessActionSubmitted += OnBusinessActionSubmitted;
			_view.Commands.BankTransferSubmitted += OnBankTransferSubmitted;
			_view.Commands.WorldChoiceSubmitted += OnWorldChoiceSubmitted;
		}

		public void Detach()
		{
			if (_view == null)
			{
				return;
			}

			_view.Commands.PromotionSubmitted -= OnPromotionSubmitted;
			_view.Commands.EquipmentPurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
			_view.Commands.SoftwarePurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
			_view.Commands.GoodsPurchaseSubmitted -= OnGoodsPurchaseSubmitted;
			_view.Commands.TournamentPlaySubmitted -= OnTournamentPlaySubmitted;
			_view.Commands.PropertyActionSubmitted -= OnPropertyActionSubmitted;
			_view.Commands.BusinessActionSubmitted -= OnBusinessActionSubmitted;
			_view.Commands.BankTransferSubmitted -= OnBankTransferSubmitted;
			_view.Commands.WorldChoiceSubmitted -= OnWorldChoiceSubmitted;
		}

		private void OnEquipmentPurchaseSubmitted(ContentId equipmentId)
		{
			if (_equipmentPurchaseBusy
				|| !_session.HasState
				|| !_equipmentTradeHandlers.TryGetHandler(out PcEquipmentTradeCommandHandler handler))
			{
				return;
			}

			_equipmentPurchaseBusy = true;
			_view.Commands.SetEquipmentPurchasesBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
						PcEquipmentTradeKind.Purchase,
						equipmentId,
						Guid.NewGuid());
					AutoSaveCommandResult result = await _autoSave.HandleAsync(_session, handler, command, CancellationToken.None);
					_runner.ShowRoomResult(_view, result);
				},
				null,
				() =>
				{
					_equipmentPurchaseBusy = false;
					_view.Commands.SetEquipmentPurchasesBusy(false);
				});
		}

		private void OnSoftwarePurchaseSubmitted(ContentId softwareId)
		{
			if (_softwarePurchaseBusy)
			{
				return;
			}

			if (!_session.HasState
				|| !_softwarePurchaseHandlers.TryGetHandler(out SoftwarePurchaseCommandHandler handler))
			{
				_view.Commands.ShowSoftwarePurchaseError();

				return;
			}

			_softwarePurchaseBusy = true;
			_view.Commands.SetSoftwarePurchasesBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(softwareId, Guid.NewGuid());
					AutoSaveCommandResult result = await _autoSave.HandleAsync(_session, handler, command, CancellationToken.None);
					_runner.ShowRoomResult(_view, result);
					_view.Commands.ShowSoftwarePurchaseResult(result);
				},
				_view.Commands.ShowSoftwarePurchaseError,
				() =>
				{
					_softwarePurchaseBusy = false;
					_view.Commands.SetSoftwarePurchasesBusy(false);
				});
		}

		private void OnGoodsPurchaseSubmitted(ContentId goodsId)
		{
			if (_goodsPurchaseBusy)
			{
				return;
			}

			if (!_session.HasState || !_goodsPurchaseHandlers.TryGetHandler(out GoodsPurchaseCommandHandler handler))
			{
				return;
			}

			_goodsPurchaseBusy = true;
			_view.Commands.SetGoodsPurchasesBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					GoodsPurchaseCommand command = new GoodsPurchaseCommand(goodsId, Guid.NewGuid());
					AutoSaveCommandResult result = await _autoSave.HandleAsync(_session, handler, command, CancellationToken.None);
					_runner.ShowRoomResult(_view, result);
				},
				null,
				() =>
				{
					_goodsPurchaseBusy = false;
					_view.Commands.SetGoodsPurchasesBusy(false);
				});
		}

		private void OnPromotionSubmitted(ContentId targetRankId)
		{
			if (_promotionCommandBusy)
			{
				return;
			}

			if (!_session.HasState || !_promotionHandlers.TryGetHandler(out PromotionCommandHandler handler))
			{
				_view.Commands.ShowPromotionCommandError();

				return;
			}

			_promotionCommandBusy = true;
			_view.Commands.SetPromotionCommandBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					GameState promotedState = _session.State;
					PromoteCareerCommand command = new PromoteCareerCommand(targetRankId, Guid.NewGuid());
					AutoSaveCommandResult result = await _autoSave.HandleAsync(_session, handler, command, CancellationToken.None);
					_view.RefreshProjection();
					_view.Commands.ShowPromotionCommandResult(result.CommandResult);
					if (result.CommandResult.Succeeded && !result.CommandResult.IsReplay && ReferenceEquals(_session.State, promotedState))
					{
						_view.ShowPromotionScene(targetRankId);
					}
					ShowPromotionSaveWarning(result);
				},
				_view.Commands.ShowPromotionCommandError,
				() =>
				{
					_promotionCommandBusy = false;
					_view.Commands.SetPromotionCommandBusy(false);
				});
		}

		private void ShowPromotionSaveWarning(AutoSaveCommandResult result)
		{
			if (!result.HasSaveWarning)
			{
				return;
			}

			string saveErrorKey = result.SaveStatus == SaveStatus.QuotaExceeded
				? "save.error.quota"
				: "save.error.failed";
			_notifications.Post(new NotificationRequest(
				_localization.Get(saveErrorKey),
				NotificationKind.Warning,
				priority: 10));
		}

		private void OnTournamentPlaySubmitted(TournamentPlayCommand command)
		{
			if (_tournamentCommandBusy)
			{
				return;
			}

			if (!_session.HasState
				|| !_tournamentPlayHandlers.TryGetHandler(out TournamentPlayCommandHandler handler))
			{
				_view.Commands.ShowTournamentCommandError();

				return;
			}

			_tournamentCommandBusy = true;
			_view.Commands.SetTournamentCommandBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					AutoSaveTournamentCommandResult result = await _autoSave.HandleAsync(
						_session,
						handler,
						command,
						CancellationToken.None);
					_view.Commands.ShowTournamentCommandResult(result.PlayResult, command.IsPractice);
				},
				_view.Commands.ShowTournamentCommandError,
				() =>
				{
					_tournamentCommandBusy = false;
					_view.Commands.SetTournamentCommandBusy(false);
				});
		}

		private void OnPropertyActionSubmitted(PropertyPanelAction action)
		{
			if (_propertyCommandBusy || !_session.HasState || _gate.IsBlocked())
			{
				return;
			}

			Func<Task<AutoSaveCommandResult>> command = CreatePropertyCommand(action);

			if (command == null)
			{
				_view.Commands.ShowPropertyCommandError();

				return;
			}

			_propertyCommandBusy = true;
			_view.Commands.SetPropertyCommandBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					AutoSaveCommandResult result = await command();
					_runner.ShowRoomResult(_view, result);
					_view.Commands.ShowPropertyCommandResult(result.CommandResult);
				},
				_view.Commands.ShowPropertyCommandError,
				() =>
				{
					_propertyCommandBusy = false;
					_view.Commands.SetPropertyCommandBusy(false);
				});
		}

		private Func<Task<AutoSaveCommandResult>> CreatePropertyCommand(PropertyPanelAction action)
		{
			switch (action.Type)
			{
				case PropertyPanelActionType.ChangeHousing:
					if (_housingChangeHandlers.TryGetHandler(out HousingChangeCommandHandler housingChangeHandler))
					{
						return () => _autoSave.HandleAsync(
							_session,
							housingChangeHandler,
							new ChangeHousingCommand(action.AssetId, Guid.NewGuid()),
							CancellationToken.None);
					}

					return null;
				case PropertyPanelActionType.PurchaseHousing:
					if (_housingPurchaseHandlers.TryGetHandler(out HousingPurchaseCommandHandler housingPurchaseHandler))
					{
						return () => _autoSave.HandleAsync(
							_session,
							housingPurchaseHandler,
							new PurchaseHousingCommand(action.AssetId, true, Guid.NewGuid()),
							CancellationToken.None);
					}

					return null;
				case PropertyPanelActionType.SellHousing:
					if (_housingSaleHandlers.TryGetHandler(out HousingSaleCommandHandler housingSaleHandler))
					{
						return () => _autoSave.HandleAsync(
							_session,
							housingSaleHandler,
							new SellHousingCommand(action.AssetId, true, Guid.NewGuid()),
							CancellationToken.None);
					}

					return null;
				case PropertyPanelActionType.PurchaseTransport:
					return CreateTransportCommand(action.AssetId, TransportTradeAction.Purchase);
				case PropertyPanelActionType.SellTransport:
					return CreateTransportCommand(action.AssetId, TransportTradeAction.Sell);
				default:
					return null;
			}
		}

		private Func<Task<AutoSaveCommandResult>> CreateTransportCommand(ContentId transportId, TransportTradeAction tradeAction)
		{
			if (!_transportTradeHandlers.TryGetHandler(out TransportTradeCommandHandler handler))
			{
				return null;
			}

			return () => _autoSave.HandleAsync(
				_session,
				handler,
				new TransportTradeCommand(transportId, tradeAction, true, Guid.NewGuid()),
				CancellationToken.None);
		}

		private void OnBusinessActionSubmitted(BusinessPanelAction action)
		{
			if (_businessCommandBusy || !_session.HasState)
			{
				return;
			}

			Func<Task<AutoSaveCommandResult>> command = CreateBusinessCommand(action);

			if (command == null)
			{
				_view.Commands.ShowBusinessCommandError();

				return;
			}

			_businessCommandBusy = true;
			_view.Commands.SetBusinessCommandBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					AutoSaveCommandResult result = await command();
					_runner.ShowRoomResult(_view, result);
					_view.Commands.ShowBusinessCommandResult(result.CommandResult);
				},
				_view.Commands.ShowBusinessCommandError,
				() =>
				{
					_businessCommandBusy = false;
					_view.Commands.SetBusinessCommandBusy(false);
				});
		}

		private Func<Task<AutoSaveCommandResult>> CreateBusinessCommand(BusinessPanelAction action)
		{
			switch (action.Type)
			{
				case BusinessPanelActionType.Purchase:
					if (_businessPurchaseHandlers.TryGetHandler(out BusinessPurchaseCommandHandler purchaseHandler))
					{
						return () => _autoSave.HandleAsync(
							_session,
							purchaseHandler,
							new PurchaseBusinessCommand(action.BusinessId, Guid.NewGuid()),
							CancellationToken.None);
					}

					return null;
				case BusinessPanelActionType.Upgrade:
					if (_businessUpgradeHandlers.TryGetHandler(out BusinessUpgradeCommandHandler upgradeHandler))
					{
						return () => _autoSave.HandleAsync(
							_session,
							upgradeHandler,
							new UpgradeBusinessCommand(action.BusinessId, Guid.NewGuid()),
							CancellationToken.None);
					}

					return null;
				default:
					return null;
			}
		}

		private void OnWorldChoiceSubmitted(WorldChoiceCommand command)
		{
			if (_worldChoiceBusy
				|| !_session.HasState
				|| _gate.IsBlocked()
				|| !_worldChoiceHandlers.TryGetHandler(out WorldChoiceCommandHandler handler))
			{
				return;
			}

			_worldChoiceBusy = true;
			_view.Commands.SetWorldChoiceBusy(true);
			_ = _runner.RunAsync(
				async () =>
				{
					AutoSaveCommandResult result = await _autoSave.HandleAsync(_session, handler, command, CancellationToken.None);
					_runner.ShowRoomResult(_view, result);
				},
				null,
				() =>
				{
					_worldChoiceBusy = false;
					_view.Commands.SetWorldChoiceBusy(false);
				});
		}

		private void OnBankTransferSubmitted(BankTransferCommand command)
		{
			if (_bankCommandBusy
				|| !_session.HasState
				|| !_bankTransferHandlers.TryGetHandler(out BankTransferCommandHandler handler))
			{
				return;
			}

			_bankCommandBusy = true;
			_ = _runner.RunAsync(
				async () =>
				{
					AutoSaveCommandResult result = await _autoSave.HandleAsync(_session, handler, command, CancellationToken.None);
					_runner.ShowRoomResult(_view, result);
				},
				null,
				() => _bankCommandBusy = false);
		}
	}
}
