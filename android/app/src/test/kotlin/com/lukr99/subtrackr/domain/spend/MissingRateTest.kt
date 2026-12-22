package com.lukr99.subtrackr.domain.spend

import com.lukr99.subtrackr.domain.currency.OfflineFallback
import com.lukr99.subtrackr.model.Money
import com.lukr99.subtrackr.model.Subscription
import org.junit.Assert.assertEquals
import org.junit.Test
import java.math.BigDecimal

class MissingRateTest {
    private fun monthly(currency: String, minorUnits: Long) =
        Subscription(id = "$currency-$minorUnits", cost = Money(currency, minorUnits, 2))

    private fun total(base: String, vararg subs: Subscription) =
        SpendCalculator.summarize(subs.toList(), base, OfflineFallback.forAnchor(base), BigDecimal("1.50")).monthlyBase

    @Test
    fun anAmountWithoutARateStaysOutOfTheTotal() {
        assertEquals(0, BigDecimal("10").compareTo(total("EUR", monthly("EUR", 1000), monthly("XYZ", 100_000))))
    }

    @Test
    fun aBaseCurrencyWithoutARateIsNotTreatedAsTheEuro() {
        assertEquals(0, BigDecimal("5").compareTo(total("XYZ", monthly("EUR", 1000), monthly("XYZ", 500))))
    }
}
