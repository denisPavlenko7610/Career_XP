using System;

namespace CareerXP.Presentation
{
	public sealed class SessionShellCommandView : IDisposable
	{
		private readonly SessionShellPanels _panels;
		private readonly Action _refreshProjection;
		private bool _disposed;

		public SessionShellCommandView(SessionShellPanels panels, Action refreshProjection)
		{
			_panels = panels ?? throw new ArgumentNullException(nameof(panels));
			_refreshProjection = refreshProjection ?? throw new ArgumentNullException(nameof(refreshProjection));
			_panels.Profile.ActionSubmitted += OnActionSubmitted;
			_panels.LifeRecovery.ActionSubmitted += OnActionSubmitted;
			_panels.ActionCards.ActionSubmitted += OnActionSubmitted;
			_panels.Room.ActionSubmitted += OnActionSubmitted;
			_panels.Room.GigSubmitted += OnGigSubmitted;
			_panels.CareerWork.PromotionRequested += OnPromotionSubmitted;
			_panels.Room.PromotionSubmitted += OnPromotionSubmitted;
			_panels.PcEquipment.PurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			_panels.Room.PartPurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			_panels.Software.PurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_panels.Room.SoftwarePurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_panels.Room.GoodsPurchaseSubmitted += OnGoodsPurchaseSubmitted;
			_panels.Software.RetryRequested += OnSoftwareRetryRequested;
			_panels.Learning.PurchaseSubmitted += OnCoursePurchaseSubmitted;
			_panels.Room.CoursePurchaseSubmitted += OnCoursePurchaseSubmitted;
			_panels.Learning.StudySubmitted += OnCourseStudySubmitted;
			_panels.Room.CourseStudySubmitted += OnCourseStudySubmitted;
			_panels.Tournament.PlaySubmitted += OnTournamentPlaySubmitted;
			_panels.Property.ActionSubmitted += OnPropertyActionSubmitted;
			_panels.Business.ActionSubmitted += OnBusinessActionSubmitted;
			_panels.Room.BankTransferSubmitted += OnBankTransferSubmitted;
			_panels.Room.WorldChoiceSubmitted += OnWorldChoiceSubmitted;
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public event Action<ContentId> GigSubmitted;

		public event Action<ContentId> PromotionSubmitted;

		public event Action<ContentId> EquipmentPurchaseSubmitted;

		public event Action<ContentId> SoftwarePurchaseSubmitted;

		public event Action<ContentId> GoodsPurchaseSubmitted;

		public event Action<ContentId> CoursePurchaseSubmitted;

		public event Action<ContentId> CourseStudySubmitted;

		public event Action<TournamentPlayCommand> TournamentPlaySubmitted;

		public event Action<PropertyPanelAction> PropertyActionSubmitted;

		public event Action<BusinessPanelAction> BusinessActionSubmitted;

		public event Action<BankTransferCommand> BankTransferSubmitted;

		public event Action<WorldChoiceCommand> WorldChoiceSubmitted;

		public void SetActionCommandBusy(Guid operationId, bool busy)
		{
			if (_disposed || operationId == Guid.Empty)
			{
				return;
			}

			_panels.Room.SetBusy(operationId, busy);
			_panels.Profile.SetBusy(operationId, busy);
			_panels.LifeRecovery.SetBusy(operationId, busy);
			_panels.ActionCards.SetBusy(operationId, busy);
		}

		public void SetGigCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Room.SetCommandBusy(busy);
		}

		public void SetWorldChoiceBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Room.SetCommandBusy(busy);
		}

		public void SetEquipmentPurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.PcEquipment.SetPurchaseBusy(busy);
			_panels.Room.SetCommandBusy(busy);
		}

		public void SetPropertyCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Property.SetBusy(busy);
			_panels.Room.SetCommandBusy(busy);
		}

		public void SetBusinessCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Business.SetBusy(busy);
			_panels.Room.SetCommandBusy(busy);
		}

		public void ShowBusinessCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Business.ShowCommandResult(result);
		}

		public void ShowBusinessCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_panels.Business.ShowCommandError();
		}

		public void ShowPropertyCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Property.ShowCommandResult(result);
		}

		public void ShowPropertyCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_panels.Property.ShowCommandError();
		}

		public void SetSoftwarePurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Software.SetPurchaseBusy(busy);
			_panels.Room.SetCommandBusy(busy);
		}

		public void SetGoodsPurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Room.SetCommandBusy(busy);
		}

		public void ShowSoftwarePurchaseResult(AutoSaveCommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			if (!result.CommandResult.Succeeded)
			{
				_refreshProjection();
			}

			_panels.Software.ShowPurchaseResult(result);
		}

		public void ShowSoftwarePurchaseError()
		{
			if (_disposed)
			{
				return;
			}

			_panels.Software.ShowPurchaseError();
		}

		public void SetLearningCommandsBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Learning.SetCommandsBusy(busy);
			_panels.Room.SetCommandBusy(busy);
		}

		public void ShowLearningCommandResult(ContentId courseId, CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Learning.ShowCommandResult(courseId, result);
		}

		public void ShowLearningCommandError(ContentId courseId)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Learning.ShowCommandError(courseId);
		}

		public void SetTournamentCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Tournament.SetCommandBusy(busy);
		}

		public void ShowTournamentCommandResult(TournamentPlayResult result, bool isPractice)
		{
			if (_disposed)
			{
				return;
			}

			_panels.Tournament.ShowCommandResult(result, isPractice);
		}

		public void ShowTournamentCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_panels.Tournament.ShowCommandError();
		}

		public void SetPromotionCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_panels.CareerWork.SetPromotionCommandBusy(busy);
			_panels.Room.SetCommandBusy(busy);
		}

		public void ShowPromotionCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_panels.CareerWork.ShowPromotionCommandResult(result);
		}

		public void ShowPromotionCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_panels.CareerWork.ShowPromotionCommandError();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_panels.Profile.ActionSubmitted -= OnActionSubmitted;
			_panels.LifeRecovery.ActionSubmitted -= OnActionSubmitted;
			_panels.ActionCards.ActionSubmitted -= OnActionSubmitted;
			_panels.Room.ActionSubmitted -= OnActionSubmitted;
			_panels.Room.GigSubmitted -= OnGigSubmitted;
			_panels.CareerWork.PromotionRequested -= OnPromotionSubmitted;
			_panels.Room.PromotionSubmitted -= OnPromotionSubmitted;
			_panels.PcEquipment.PurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
			_panels.Room.PartPurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
			_panels.Software.PurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
			_panels.Room.SoftwarePurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
			_panels.Room.GoodsPurchaseSubmitted -= OnGoodsPurchaseSubmitted;
			_panels.Software.RetryRequested -= OnSoftwareRetryRequested;
			_panels.Learning.PurchaseSubmitted -= OnCoursePurchaseSubmitted;
			_panels.Room.CoursePurchaseSubmitted -= OnCoursePurchaseSubmitted;
			_panels.Learning.StudySubmitted -= OnCourseStudySubmitted;
			_panels.Room.CourseStudySubmitted -= OnCourseStudySubmitted;
			_panels.Tournament.PlaySubmitted -= OnTournamentPlaySubmitted;
			_panels.Property.ActionSubmitted -= OnPropertyActionSubmitted;
			_panels.Business.ActionSubmitted -= OnBusinessActionSubmitted;
			_panels.Room.BankTransferSubmitted -= OnBankTransferSubmitted;
			_panels.Room.WorldChoiceSubmitted -= OnWorldChoiceSubmitted;
			ActionSubmitted = null;
			GigSubmitted = null;
			PromotionSubmitted = null;
			EquipmentPurchaseSubmitted = null;
			SoftwarePurchaseSubmitted = null;
			GoodsPurchaseSubmitted = null;
			CoursePurchaseSubmitted = null;
			CourseStudySubmitted = null;
			TournamentPlaySubmitted = null;
			PropertyActionSubmitted = null;
			BusinessActionSubmitted = null;
			BankTransferSubmitted = null;
			WorldChoiceSubmitted = null;
		}

		private void OnActionSubmitted(PerformActionCommand command)
		{
			ActionSubmitted?.Invoke(command);
		}

		private void OnGigSubmitted(ContentId gigId)
		{
			GigSubmitted?.Invoke(gigId);
		}

		private void OnPromotionSubmitted(ContentId targetRankId)
		{
			PromotionSubmitted?.Invoke(targetRankId);
		}

		private void OnEquipmentPurchaseSubmitted(ContentId equipmentId)
		{
			EquipmentPurchaseSubmitted?.Invoke(equipmentId);
		}

		private void OnGoodsPurchaseSubmitted(ContentId goodsId)
		{
			GoodsPurchaseSubmitted?.Invoke(goodsId);
		}

		private void OnSoftwarePurchaseSubmitted(ContentId softwareId)
		{
			SoftwarePurchaseSubmitted?.Invoke(softwareId);
		}

		private void OnCoursePurchaseSubmitted(ContentId courseId)
		{
			CoursePurchaseSubmitted?.Invoke(courseId);
		}

		private void OnCourseStudySubmitted(ContentId courseId)
		{
			CourseStudySubmitted?.Invoke(courseId);
		}

		private void OnTournamentPlaySubmitted(TournamentPlayCommand command)
		{
			TournamentPlaySubmitted?.Invoke(command);
		}

		private void OnPropertyActionSubmitted(PropertyPanelAction action)
		{
			PropertyActionSubmitted?.Invoke(action);
		}

		private void OnBusinessActionSubmitted(BusinessPanelAction action)
		{
			BusinessActionSubmitted?.Invoke(action);
		}

		private void OnBankTransferSubmitted(BankTransferCommand command)
		{
			BankTransferSubmitted?.Invoke(command);
		}

		private void OnWorldChoiceSubmitted(WorldChoiceCommand command)
		{
			WorldChoiceSubmitted?.Invoke(command);
		}

		private void OnSoftwareRetryRequested()
		{
			_refreshProjection();
			_panels.Software.ClearPurchaseStatus();
		}
	}
}
