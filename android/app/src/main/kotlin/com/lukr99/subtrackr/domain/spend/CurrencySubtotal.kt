package com.lukr99.subtrackr.domain.spend

import java.math.BigDecimal

/** Active spend in one source currency. [monthlyBase] is null when there is no rate to the base currency. */
data class CurrencySubtotal(
    val currency: String,
    val monthly: BigDecimal,
    val yearly: BigDecimal,
    val monthlyBase: BigDecimal?,
)
