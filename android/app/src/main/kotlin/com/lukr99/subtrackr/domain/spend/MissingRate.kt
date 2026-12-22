package com.lukr99.subtrackr.domain.spend

/** What the screens say when a currency has no exchange rate (SPEC.md section 3.1). */
object MissingRate {
    /** Shown in place of an amount, a cost per use or a verdict that needs a rate. */
    const val FIGURE = "No rate"

    /** A currency code as shown to the user; a blank one reads "?". */
    fun label(currency: String): String = currency.ifBlank { "?" }

    /** Which currencies the totals leave out, or an empty string when none. */
    fun note(currencies: List<String>): String =
        if (currencies.isEmpty()) {
            ""
        } else {
            "No exchange rate for ${currencies.joinToString(", ", transform = ::label)}. " +
                "Those amounts are left out of the totals."
        }
}
