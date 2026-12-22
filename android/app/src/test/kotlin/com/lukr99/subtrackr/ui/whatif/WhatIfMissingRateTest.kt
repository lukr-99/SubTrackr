package com.lukr99.subtrackr.ui.whatif

import android.app.Application
import androidx.compose.ui.test.assertTextEquals
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onNodeWithTag
import com.lukr99.subtrackr.domain.currency.OfflineFallback
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config
import java.math.BigDecimal

/** What-if with a base currency that has no rate (SPEC.md section 3.1). The form starts at 9.99 EUR. */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35], application = Application::class)
class WhatIfMissingRateTest {
    @get:Rule
    val compose = createComposeRule()

    @Test
    fun anAmountWithoutARateLeavesTheTotalAloneAndSaysSo() {
        compose.setContent {
            WhatIfScreen(
                baseCurrency = "XYZ",
                currentMonthly = BigDecimal("5"),
                currentMissing = emptyList(),
                rates = OfflineFallback.forAnchor("XYZ"),
                worthThreshold = BigDecimal("1.50"),
            )
        }

        compose.onNodeWithTag(WhatIfTags.NEW_TOTAL).assertTextEquals("XYZ5.00")
        compose.onNodeWithTag(WhatIfTags.MISSING_RATE)
            .assertTextEquals("No exchange rate for EUR. Those amounts are left out of the totals.")
    }
}
