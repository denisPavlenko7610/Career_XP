using System;

namespace CareerXP
{
	public readonly struct UnpaidRentEvent
	{
		public UnpaidRentEvent(long minute, long rentMinor, long availableMinor)
		{
			if (minute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minute), minute, "minute must not be negative");
			}

			if (rentMinor <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(rentMinor), rentMinor, "rentMinor must be positive");
			}

			if (availableMinor < 0 || availableMinor >= rentMinor)
			{
				throw new ArgumentOutOfRangeException(nameof(availableMinor), availableMinor, "availableMinor must be below rentMinor");
			}

			Minute = minute;
			RentMinor = rentMinor;
			AvailableMinor = availableMinor;
			ShortfallMinor = rentMinor - availableMinor;
		}

		public long Minute { get; }

		public long RentMinor { get; }

		public long AvailableMinor { get; }

		public long ShortfallMinor { get; }
	}

	public static class PeriodScheduler
	{
		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank)
		{
			return Process(calendar, fromMinute, toMinute, bank, null);
		}

		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank,
			Action<long, long, Money> interestAccrued)
		{
			return Process(
				calendar,
				fromMinute,
				toMinute,
				bank,
				HousingSnapshot.Starting,
				Money.Zero,
				interestAccrued,
				null,
				out HousingSnapshot housingAfter,
				out Money walletAfter);
		}

		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank,
			HousingSnapshot housing,
			Money wallet,
			Action<long, long, Money> interestAccrued,
			Action<long, Money> rentPaid,
			out HousingSnapshot housingAfter,
			out Money walletAfter)
		{
			return Process(
				calendar,
				fromMinute,
				toMinute,
				bank,
				housing,
				wallet,
				TransportSnapshot.Empty,
				null,
				null,
				interestAccrued,
				rentPaid,
				null,
				null,
				null,
				out housingAfter,
				out walletAfter);
		}

		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank,
			HousingSnapshot housing,
			Money wallet,
			Action<long, long, Money> interestAccrued,
			Action<long, Money> rentPaid,
			Action<UnpaidRentEvent> rentUnpaid,
			out HousingSnapshot housingAfter,
			out Money walletAfter)
		{
			return Process(
				calendar,
				fromMinute,
				toMinute,
				bank,
				housing,
				wallet,
				TransportSnapshot.Empty,
				null,
				null,
				interestAccrued,
				rentPaid,
				rentUnpaid,
				null,
				null,
				out housingAfter,
				out walletAfter);
		}

		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank,
			HousingSnapshot housing,
			Money wallet,
			TransportSnapshot transport,
			ContentCatalog<HousingDefinition> housingCatalog,
			ContentCatalog<TransportDefinition> transportCatalog,
			Action<long, long, Money> interestAccrued,
			Action<long, Money> rentPaid,
			Action<long, ContentId, Money> housingMaintenancePaid,
			Action<long, ContentId, Money> transportMaintenancePaid,
			out HousingSnapshot housingAfter,
			out Money walletAfter)
		{
			return Process(
				calendar,
				fromMinute,
				toMinute,
				bank,
				housing,
				wallet,
				transport,
				housingCatalog,
				transportCatalog,
				interestAccrued,
				rentPaid,
				null,
				housingMaintenancePaid,
				transportMaintenancePaid,
				out housingAfter,
				out walletAfter);
		}

		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank,
			HousingSnapshot housing,
			Money wallet,
			TransportSnapshot transport,
			ContentCatalog<HousingDefinition> housingCatalog,
			ContentCatalog<TransportDefinition> transportCatalog,
			Action<long, long, Money> interestAccrued,
			Action<long, Money> rentPaid,
			Action<UnpaidRentEvent> rentUnpaid,
			Action<long, ContentId, Money> housingMaintenancePaid,
			Action<long, ContentId, Money> transportMaintenancePaid,
			out HousingSnapshot housingAfter,
			out Money walletAfter)
		{
			if (calendar == null)
			{
				throw new ArgumentNullException(nameof(calendar));
			}

			if (fromMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(fromMinute), fromMinute, "fromMinute must not be negative");
			}

			if (toMinute < fromMinute)
			{
				throw new ArgumentOutOfRangeException(nameof(toMinute), toMinute, "toMinute must not be before fromMinute");
			}

			BankAccount account = null;

			if (bank != null)
			{
				account = new BankAccount(new Wallet(Money.Zero));
				account.Restore(bank);
			}

			HousingSnapshot currentHousing = housing ?? HousingSnapshot.Starting;
			TransportSnapshot currentTransport = transport ?? TransportSnapshot.Empty;
			Money currentWallet = wallet;
			long currentMinute = fromMinute;

			while (currentMinute < toMinute)
			{
				long remainingMinutes = toMinute - currentMinute;
				long minutesToHour = calendar.MinutesUntilNext(ClockPeriod.Hour, currentMinute);
				long minutesToDay = calendar.MinutesUntilNext(ClockPeriod.Day, currentMinute);
				long minutesToMonth = calendar.MinutesUntilNext(ClockPeriod.Month, currentMinute);
				long minutesToRent = long.MaxValue;

				if (currentHousing.HasRental)
				{
					if (currentHousing.NextRentPaymentMinute <= currentMinute)
					{
						throw new InvalidOperationException("The rent payment date must be after the current time");
					}

					minutesToRent = currentHousing.NextRentPaymentMinute - currentMinute;
				}

				long step = Math.Min(remainingMinutes, Math.Min(minutesToHour, Math.Min(minutesToDay, Math.Min(minutesToMonth, minutesToRent))));

				currentMinute += step;
				bool processMonthClose = step == minutesToMonth;
				bool processMonthlyMaintenance = false;
				long closedMonth = processMonthClose ? currentMinute / calendar.MinutesPerMonth : 0;

				if (processMonthClose && account != null)
				{
					if (closedMonth > account.LastInterestMonth)
					{
						processMonthlyMaintenance = true;

						if (!account.TryAccrueMonthlyInterest(closedMonth, out Money interest))
						{
							throw new OverflowException("monthly interest would exceed the maximum deposit balance");
						}

						if (!interest.IsZero)
						{
							interestAccrued?.Invoke(closedMonth, currentMinute, interest);
						}
					}
				}

				if (step == minutesToRent)
				{
					Money rent = Money.FromCents(currentHousing.MonthlyRentMinor);

					if (currentWallet.TrySubtract(rent, out Money balanceAfterRent))
					{
						currentWallet = balanceAfterRent;
						rentPaid?.Invoke(currentMinute, rent);

						if (currentMinute > long.MaxValue - calendar.MinutesPerMonth)
						{
							currentHousing = new HousingSnapshot(
								HousingSnapshot.Starting.ActiveHousingId,
								0,
								0,
								currentHousing.OwnedHousingIds);
						}
						else
						{
							currentHousing = new HousingSnapshot(
								currentHousing.ActiveHousingId,
								currentHousing.MonthlyRentMinor,
								currentMinute + calendar.MinutesPerMonth,
								currentHousing.OwnedHousingIds);
						}
					}
					else
					{
						rentUnpaid?.Invoke(new UnpaidRentEvent(currentMinute, rent.Cents, currentWallet.Cents));
						currentHousing = new HousingSnapshot(
							HousingSnapshot.Starting.ActiveHousingId,
							0,
							0,
							currentHousing.OwnedHousingIds);
					}
				}

				if (processMonthlyMaintenance)
				{
					currentWallet = ChargeMonthlyMaintenance(
						currentWallet,
						account,
						closedMonth,
						currentHousing,
						currentTransport,
						housingCatalog,
						transportCatalog,
						housingMaintenancePaid,
						transportMaintenancePaid);
				}
			}

			housingAfter = currentHousing;
			walletAfter = currentWallet;

			return account != null ? account.Capture() : null;
		}

		private static Money ChargeMonthlyMaintenance(
			Money wallet,
			BankAccount account,
			long closedMonth,
			HousingSnapshot housing,
			TransportSnapshot transport,
			ContentCatalog<HousingDefinition> housingCatalog,
			ContentCatalog<TransportDefinition> transportCatalog,
			Action<long, ContentId, Money> housingMaintenancePaid,
			Action<long, ContentId, Money> transportMaintenancePaid)
		{
			Money currentWallet = wallet;

			if (housingCatalog != null)
			{
				foreach (ContentId housingId in housing.OwnedHousingIds)
				{
					if (!housingCatalog.TryGet(housingId, out HousingDefinition definition) || definition.MaintenanceMinorMonthly <= 0)
					{
						continue;
					}

					Money maintenance = Money.FromCents(definition.MaintenanceMinorMonthly);

					if (TryPayMaintenance(currentWallet, account, maintenance, out Money balanceAfterMaintenance))
					{
						currentWallet = balanceAfterMaintenance;
						housingMaintenancePaid?.Invoke(closedMonth, housingId, maintenance);
					}
				}
			}

			if (transportCatalog != null
				&& transport.ActiveTransportId.HasValue
				&& transportCatalog.TryGet(transport.ActiveTransportId.Value, out TransportDefinition transportDefinition)
				&& transportDefinition.MaintenanceMinorMonthly > 0)
			{
				Money maintenance = Money.FromCents(transportDefinition.MaintenanceMinorMonthly);

				if (TryPayMaintenance(currentWallet, account, maintenance, out Money balanceAfterMaintenance))
				{
					currentWallet = balanceAfterMaintenance;
					transportMaintenancePaid?.Invoke(closedMonth, transport.ActiveTransportId.Value, maintenance);
				}
			}

			return currentWallet;
		}

		private static bool TryPayMaintenance(Money wallet, BankAccount account, Money cost, out Money walletAfter)
		{
			if (wallet.TrySubtract(cost, out walletAfter))
			{
				return true;
			}

			Money shortfall = Money.FromCents(cost.Cents - wallet.Cents);
			bool paid = account.TryDebitDeposit(shortfall);
			walletAfter = paid ? Money.Zero : wallet;

			return paid;
		}
	}
}