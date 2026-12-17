mergeInto(LibraryManager.library, {
	CareerXpReadSave: function(outputPointer) {
		var value;

		try {
			value = localStorage.getItem('career_xp.save.v1');
		} catch (error) {
			HEAPU32[outputPointer >> 2] = 0;
			return 2;
		}

		if (value === null) {
			HEAPU32[outputPointer >> 2] = 0;
			return 1;
		}

		HEAPU32[outputPointer >> 2] = stringToNewUTF8(value);
		return 0;
	},
	CareerXpWriteSave: function(payloadPointer) {
		var payload = UTF8ToString(payloadPointer);
		var previous;

		try {
			previous = localStorage.getItem('career_xp.save.v1');
			localStorage.setItem('career_xp.save.v1', payload);

			if (localStorage.getItem('career_xp.save.v1') === payload) {
				return 0;
			}

			if (previous === null) {
				localStorage.removeItem('career_xp.save.v1');
			} else {
				localStorage.setItem('career_xp.save.v1', previous);
			}

			return 3;
		} catch (error) {
			try {
				if (previous === null) {
					localStorage.removeItem('career_xp.save.v1');
				} else if (previous !== undefined) {
					localStorage.setItem('career_xp.save.v1', previous);
				}
			} catch (rollbackError) {
			}

			if (error && (error.name === 'QuotaExceededError' || error.name === 'NS_ERROR_DOM_QUOTA_REACHED')) {
				return 1;
			}

			return 2;
		}
	},
	CareerXpDeleteSave: function() {
		var previous;

		try {
			previous = localStorage.getItem('career_xp.save.v1');
			localStorage.removeItem('career_xp.save.v1');

			if (localStorage.getItem('career_xp.save.v1') === null) {
				return 0;
			}

			if (previous !== null) {
				localStorage.setItem('career_xp.save.v1', previous);
			}

			return 3;
		} catch (error) {
			try {
				if (previous !== null && previous !== undefined) {
					localStorage.setItem('career_xp.save.v1', previous);
				}
			} catch (rollbackError) {
			}

			return 2;
		}
	},
	CareerXpFreeSaveString: function(pointer) {
		_free(pointer);
	},
	CareerXpSetVerificationTitle: function(titlePointer) {
		document.title = UTF8ToString(titlePointer);
	}
});